using System.Globalization;
using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using App.Modules.Wikis.Infrastructure.Persistence.EF;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>
    /// Imports missing system-wiki records from the mirror files, with identity checks and quarantine.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: implement <see cref="IWikiMirrorRecovery"/>. A wiki folder is recognised by its <c>wiki.yaml</c>;
    /// each page folder by its <c>current.yaml</c>; a draft by its <c>draft.yaml</c>. Every file must agree with its
    /// folder: the page folder's name equals the id in the header, the header's wiki equals the wiki's id, the path
    /// is legal, and the wiki folders above agree with <c>wiki.yaml</c>.
    /// </para>
    /// <para>
    /// Constellation: files come through <see cref="IWikiContentFiles"/>; rows are written with the module's own
    /// context inside <see cref="WikiMirrorScope"/> so the import is not mirrored back. Invariants: a record already
    /// in the database is skipped (the database wins); a path already taken by another page is a conflict, reported
    /// and left alone; media bytes are not restored here (reported, a recorded deferral). Rejected alternative:
    /// trusting folder names above the record, which are routing only.
    /// </para>
    /// </remarks>
    internal sealed class WikiMirrorRecoveryService : IWikiMirrorRecovery
    {
        private readonly ModuleDbContext _db;
        private readonly IWikiContentFiles _files;
        private readonly WikiConfigurationsGroup _configuration;

        /// <summary>Initialises a new instance of the <see cref="WikiMirrorRecoveryService"/> class.</summary>
        /// <param name="db">The Wikis module database context.</param>
        /// <param name="files">The file port.</param>
        /// <param name="configuration">The wiki configuration.</param>
        public WikiMirrorRecoveryService(ModuleDbContext db, IWikiContentFiles files, WikiConfigurationsGroup configuration)
        {
            this._db = db ?? throw new ArgumentNullException(nameof(db));
            this._files = files ?? throw new ArgumentNullException(nameof(files));
            this._configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        /// <inheritdoc />
        public async Task<WikiMirrorRecoveryReport> ImportMissingAsync(CancellationToken cancellationToken = default)
        {
            WikiMirrorRecoveryReport report = new WikiMirrorRecoveryReport
            {
                Available = this._configuration.RecoveryImportEnabled && this._files.IsAvailable,
            };

            if (!report.Available)
            {
                return report;
            }

            foreach (WikiSubjectKind kind in new[] { WikiSubjectKind.App, WikiSubjectKind.Module })
            {
                string? root = WikiMirrorLayout.RootFor(kind, this._configuration);
                if (root is null)
                {
                    continue;
                }

                IReadOnlyList<string> paths = await this._files.ListAsync(root, cancellationToken).ConfigureAwait(false);
                foreach (IGrouping<string, string> wikiGroup in paths
                    .Where(p => !p.StartsWith(root + "/" + WikiMirrorLayout.QuarantineFolderName + "/", StringComparison.Ordinal))
                    .GroupBy(p => WikiFolderOf(root, p))
                    .Where(g => g.Key.Length > 0)
                    .OrderBy(g => g.Key, StringComparer.Ordinal))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await this.ImportWikiAsync(kind, root, wikiGroup.Key, wikiGroup.ToList(), report, cancellationToken).ConfigureAwait(false);
                }
            }

            return report;
        }

        /// <summary>Gets the wiki folder (<c>root/subject/key</c>) a path belongs to, or empty when too shallow.</summary>
        private static string WikiFolderOf(string root, string path)
        {
            string[] segments = path[(root.Length + 1)..].Split('/');
            return segments.Length >= 3 ? root + "/" + segments[0] + "/" + segments[1] : string.Empty;
        }

        private async Task ImportWikiAsync(
            WikiSubjectKind kind,
            string root,
            string wikiFolder,
            List<string> files,
            WikiMirrorRecoveryReport report,
            CancellationToken cancellationToken)
        {
            string wikiFilePath = WikiMirrorLayout.WikiFile(wikiFolder);
            WikiFileReadResult wikiRead = await this._files.ReadTextAsync(wikiFilePath, cancellationToken).ConfigureAwait(false);
            if (!wikiRead.Found || wikiRead.Content is null)
            {
                report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_RECOVERY_NO_WIKI_FILE", wikiFolder, "A folder of page files has no wiki.yaml, so it cannot be restored."));
                return;
            }

            report.WikisDiscovered++;
            if (!WikiMirrorCodec.TryParseWiki(wikiRead.Content, out WikiMirrorWikiDocument doc, out string parseError)
                || !this.WikiFolderAgrees(kind, root, wikiFolder, doc, out string disagreement))
            {
                string reason = string.IsNullOrEmpty(parseError) ? "The wiki folders do not agree with wiki.yaml." : parseError;
                await this.QuarantineAsync(root, wikiFilePath, "WIKI_RECOVERY_INVALID", reason, report, cancellationToken).ConfigureAwait(false);
                return;
            }

            Wiki? wiki = await this._db.Wikis.FirstOrDefaultAsync(w => w.Id == doc.Id, cancellationToken).ConfigureAwait(false);
            using IDisposable guard = WikiMirrorScope.Enter();

            if (wiki is null)
            {
                bool clash = await this._db.Wikis.AnyAsync(
                        w => w.SubjectKind == kind && w.SubjectId == doc.SubjectId && w.Key == doc.Key && w.CultureCode == doc.CultureCode,
                        cancellationToken)
                    .ConfigureAwait(false);
                if (clash)
                {
                    report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_RECOVERY_CONFLICT", wikiFilePath, "Another wiki already has this subject, key and language; the files were left alone."));
                    return;
                }

                wiki = this.CreateWiki(kind, doc);
                this._db.Wikis.Add(wiki);
                foreach (WikiMirrorGrant grant in doc.Grants)
                {
                    this._db.WikiAcls.Add(new WikiAcl
                    {
                        Id = grant.Id,
                        WikiFK = grant.PageId.HasValue ? null : wiki.Id,
                        WikiPageFK = grant.PageId,
                        PathPrefix = grant.PageId.HasValue ? null : grant.PathPrefix,
                        PrincipalId = grant.PrincipalId,
                        PrincipalType = grant.PrincipalType,
                        PermissionKey = grant.PermissionKey,
                    });
                }

                report.WikisImported++;
            }

            Dictionary<Guid, WikiPage> pages = await this._db.WikiPages
                .Where(p => p.WikiFK == wiki.Id)
                .ToDictionaryAsync(p => p.Id, cancellationToken)
                .ConfigureAwait(false);
            HashSet<string> takenPaths = pages.Values.Select(p => p.Path).ToHashSet(StringComparer.Ordinal);

            foreach (string current in files.Where(f => f.EndsWith("/" + WikiMirrorLayout.CurrentFileName, StringComparison.Ordinal)).OrderBy(f => f, StringComparer.Ordinal))
            {
                await this.ImportPageAsync(root, wiki, current, pages, takenPaths, report, cancellationToken).ConfigureAwait(false);
            }

            // Pages are saved before drafts so a draft can name a page that was just imported.
            await this._db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            foreach (string draftPath in files.Where(f => f.EndsWith("/" + WikiMirrorLayout.DraftFileName, StringComparison.Ordinal)).OrderBy(f => f, StringComparer.Ordinal))
            {
                await this.ImportDraftAsync(root, wiki, draftPath, pages, report, cancellationToken).ConfigureAwait(false);
            }

            await this._db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            int mediaFiles = files.Count(f => f.Contains("/" + WikiMirrorLayout.MediaFolderName + "/", StringComparison.Ordinal));
            if (mediaFiles > 0)
            {
                report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_RECOVERY_MEDIA_NOT_RESTORED", wikiFolder, mediaFiles.ToString(CultureInfo.InvariantCulture) + " media files were found; restoring media bytes is not implemented yet and the files were left in place."));
            }
        }

        private async Task ImportPageAsync(
            string root,
            Wiki wiki,
            string path,
            Dictionary<Guid, WikiPage> pages,
            HashSet<string> takenPaths,
            WikiMirrorRecoveryReport report,
            CancellationToken cancellationToken)
        {
            WikiFileReadResult read = await this._files.ReadTextAsync(path, cancellationToken).ConfigureAwait(false);
            if (!read.Found || read.Content is null)
            {
                report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_RECOVERY_UNREADABLE", path, "The file could not be read."));
                return;
            }

            string folderName = path.Split('/')[^2];
            if (!WikiMirrorCodec.TryParsePage(read.Content, out WikiMirrorPageDocument page, out string error)
                || page.DraftId.HasValue
                || !Guid.TryParse(folderName, out Guid folderId)
                || folderId != page.Id
                || page.WikiId != wiki.Id
                || !WikiPathRules.TryNormalisePath(page.Path, out string normalised)
                || !string.Equals(normalised, page.Path, StringComparison.Ordinal))
            {
                await this.QuarantineAsync(root, path, "WIKI_RECOVERY_INVALID", string.IsNullOrEmpty(error) ? "The file does not agree with its folder, wiki or path." : error, report, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (pages.ContainsKey(page.Id))
            {
                return;
            }

            if (takenPaths.Contains(page.Path))
            {
                report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_RECOVERY_CONFLICT", path, "Another page already has this path; the file was left alone."));
                return;
            }

            string body = WikiContentHasher.Normalise(page.Body);
            WikiPage created = new WikiPage
            {
                Id = page.Id,
                WikiFK = wiki.Id,
                Path = page.Path,
                Slug = WikiPathRules.DeriveSlug(page.Path),
                Title = page.Title,
                Description = page.Description,
                Enabled = true,
                Body = body,
                ContentFormatKey = string.IsNullOrWhiteSpace(page.Format) ? this._configuration.DefaultContentFormatKey : page.Format,
                ContentHash = WikiContentHasher.ComputeHash(body),
                LifecycleState = Enum.TryParse(page.State, ignoreCase: true, out RecordLifecycleState state) && state == RecordLifecycleState.Released
                    ? RecordLifecycleState.Released
                    : RecordLifecycleState.Draft,
                ReleasedOnUtc = page.ReleasedOnUtc,
                MirrorState = WikiMirrorState.InSync,
                MirrorVerifiedOnUtc = DateTime.UtcNow,
            };

            this._db.WikiPages.Add(created);
            pages[created.Id] = created;
            takenPaths.Add(created.Path);
            report.PagesImported++;
        }

        private async Task ImportDraftAsync(
            string root,
            Wiki wiki,
            string path,
            Dictionary<Guid, WikiPage> pages,
            WikiMirrorRecoveryReport report,
            CancellationToken cancellationToken)
        {
            WikiFileReadResult read = await this._files.ReadTextAsync(path, cancellationToken).ConfigureAwait(false);
            if (!read.Found || read.Content is null)
            {
                report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_RECOVERY_UNREADABLE", path, "The file could not be read."));
                return;
            }

            string folderName = path.Split('/')[^2];
            if (!WikiMirrorCodec.TryParsePage(read.Content, out WikiMirrorPageDocument draft, out string error)
                || !draft.DraftId.HasValue
                || !Guid.TryParse(folderName, out Guid folderId)
                || folderId != draft.Id
                || draft.WikiId != wiki.Id)
            {
                await this.QuarantineAsync(root, path, "WIKI_RECOVERY_INVALID", string.IsNullOrEmpty(error) ? "The draft does not agree with its folder or wiki." : error, report, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (!pages.ContainsKey(draft.Id))
            {
                await this.QuarantineAsync(root, path, "WIKI_RECOVERY_ORPHAN_DRAFT", "The draft names a page that does not exist.", report, cancellationToken).ConfigureAwait(false);
                return;
            }

            WikiPageDraft? existing = await this._db.WikiPageDrafts.FirstOrDefaultAsync(d => d.WikiPageFK == draft.Id, cancellationToken).ConfigureAwait(false);
            if (existing is { IsOpen: true })
            {
                return;
            }

            string body = WikiContentHasher.Normalise(draft.Body);
            WikiPageDraft row = existing ?? new WikiPageDraft { Id = draft.DraftId.Value, WikiPageFK = draft.Id };
            row.IsOpen = true;
            row.Title = draft.Title;
            row.Description = draft.Description;
            row.Body = body;
            row.ContentFormatKey = string.IsNullOrWhiteSpace(draft.Format) ? this._configuration.DefaultContentFormatKey : draft.Format;
            row.ContentHash = WikiContentHasher.ComputeHash(body);
            row.BasedOnContentHash = draft.BasedOnContentHash;
            row.LifecycleState = Enum.TryParse(draft.State, ignoreCase: true, out RecordLifecycleState draftState) && draftState == RecordLifecycleState.ForReview
                ? RecordLifecycleState.ForReview
                : RecordLifecycleState.Draft;
            row.MirrorState = WikiMirrorState.InSync;
            row.MirrorVerifiedOnUtc = DateTime.UtcNow;

            if (existing is null)
            {
                this._db.WikiPageDrafts.Add(row);
            }

            report.DraftsImported++;
        }

        private Wiki CreateWiki(WikiSubjectKind kind, WikiMirrorWikiDocument doc)
        {
            return new Wiki
            {
                Id = doc.Id,
                SubjectKind = kind,
                SubjectId = doc.SubjectId,
                CultureCode = doc.CultureCode,
                Key = doc.Key,
                Title = doc.Title,
                Description = doc.Description,
                Enabled = doc.Enabled,
                ReleaseMode = Enum.TryParse(doc.ReleaseMode, ignoreCase: true, out WikiReleaseMode mode) ? mode : WikiReleaseMode.Direct,
                RequiresReview = doc.RequiresReview,
                IsSystemContent = true,
            };
        }

        private bool WikiFolderAgrees(WikiSubjectKind kind, string root, string wikiFolder, WikiMirrorWikiDocument doc, out string disagreement)
        {
            disagreement = string.Empty;
            bool valid = string.Equals(doc.SubjectKind, kind.ToString(), StringComparison.Ordinal)
                && WikiPathRules.IsValidKey(doc.Key)
                && WikiPathRules.IsValidCulture(doc.CultureCode)
                && string.Equals(WikiMirrorLayout.WikiFolder(root, doc.SubjectId, doc.Key, doc.CultureCode), wikiFolder, StringComparison.Ordinal);
            if (!valid)
            {
                disagreement = "The folders above wiki.yaml do not match its kind, subject, key and language.";
            }

            return valid;
        }

        /// <summary>
        /// Moves a file that failed an identity check to the quarantine folder; the original is removed only after
        /// the copy is written.
        /// </summary>
        private async Task QuarantineAsync(
            string root,
            string path,
            string code,
            string reason,
            WikiMirrorRecoveryReport report,
            CancellationToken cancellationToken)
        {
            report.Diagnostics.Add(new WikiMirrorDiagnostic(code, path, reason));

            WikiFileReadResult read = await this._files.ReadTextAsync(path, cancellationToken).ConfigureAwait(false);
            if (!read.Found || read.Content is null)
            {
                return;
            }

            WikiFileWriteResult copy = await this._files.WriteTextAsync(WikiMirrorLayout.QuarantinePath(root, path), read.Content, cancellationToken).ConfigureAwait(false);
            if (copy.Succeeded)
            {
                await this._files.DeleteAsync(path, cancellationToken).ConfigureAwait(false);
                report.Quarantined++;
            }
        }
    }
}
