using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.ObjectStorage.Models.Enums;
using App.Modules.Sys.Shared.Domains.Persistence.ObjectStorage.Services;
using App.Modules.Wikis.Domain.Domains.Wikis;
using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using App.Modules.Wikis.Infrastructure.Persistence.EF;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>
    /// Writes system-wiki records to <c>BASE.Contents</c> after the database has saved them, proves each write by
    /// reading it back, and sweeps for drift (ADR-044 decision 6).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: make the second place of the two-place save trustworthy. Each file is written atomically, read
    /// back, and compared with the row's content hash; only then is the record marked <c>InSync</c>. A failed or
    /// unverified write leaves the record <c>Pending</c> for the sweep, and never fails the save.
    /// </para>
    /// <para>
    /// Constellation: the post-commit handlers call the <c>Sync*</c> methods; startup and the settings page call
    /// <see cref="SweepAsync"/>; the files go through <see cref="IWikiContentFiles"/> and the layout and text shape
    /// are <see cref="WikiMirrorLayout"/> and <see cref="WikiMirrorCodec"/>. The writer uses its own scoped database
    /// context, and saves its state change inside <see cref="WikiMirrorScope"/> so that save is not mirrored again.
    /// </para>
    /// <para>
    /// Invariants: only wikis flagged as system content are written; the database wins, except that a file that
    /// differs from a row that was last verified in sync is reported as a conflict and not overwritten, because
    /// someone changed the file. Rejected alternative: a wiki-specific atomic file writer (a fourth bespoke mirror).
    /// </para>
    /// </remarks>
    internal sealed class WikiMirrorWriter : IWikiMirrorWriter
    {
        private readonly ModuleDbContext _db;
        private readonly IWikiContentFiles _files;
        private readonly WikiConfigurationsGroup _configuration;
        private readonly IObjectStorageService _storage;
        private readonly IAppLogger _logger;

        /// <summary>Initialises a new instance of the <see cref="WikiMirrorWriter"/> class.</summary>
        /// <param name="db">The Wikis module database context (its own scope).</param>
        /// <param name="files">The file port.</param>
        /// <param name="configuration">The wiki configuration.</param>
        /// <param name="storage">The object store media bytes are read from.</param>
        /// <param name="logger">The logger.</param>
        public WikiMirrorWriter(
            ModuleDbContext db,
            IWikiContentFiles files,
            WikiConfigurationsGroup configuration,
            IObjectStorageService storage,
            IAppLogger logger)
        {
            this._db = db ?? throw new ArgumentNullException(nameof(db));
            this._files = files ?? throw new ArgumentNullException(nameof(files));
            this._configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            this._storage = storage ?? throw new ArgumentNullException(nameof(storage));
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private bool Active => this._configuration.MirrorEnabled && this._files.IsAvailable;

        /// <inheritdoc />
        public async Task SyncWikiAsync(Guid wikiOrPageId, CancellationToken cancellationToken = default)
        {
            if (!this.Active)
            {
                return;
            }

            // A page-scoped grant names a page; resolve it to its wiki.
            Guid wikiId = await this._db.Wikis.AsNoTracking().Where(w => w.Id == wikiOrPageId).Select(w => w.Id).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            if (wikiId == Guid.Empty)
            {
                wikiId = await this._db.WikiPages.AsNoTracking().Where(p => p.Id == wikiOrPageId).Select(p => p.WikiFK).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            }

            Wiki? wiki = wikiId == Guid.Empty ? null : await this._db.Wikis.AsNoTracking().FirstOrDefaultAsync(w => w.Id == wikiId, cancellationToken).ConfigureAwait(false);
            if (wiki is null || !wiki.IsSystemContent || WikiMirrorLayout.RootFor(wiki.SubjectKind, this._configuration) is not string root)
            {
                return;
            }

            await this.WriteWikiFileAsync(wiki, root, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task SyncPageAsync(Guid pageId, CancellationToken cancellationToken = default)
        {
            if (!this.Active)
            {
                return;
            }

            WikiPage? page = await this._db.WikiPages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pageId, cancellationToken).ConfigureAwait(false);
            if (page is null)
            {
                return;
            }

            Wiki? wiki = await this._db.Wikis.AsNoTracking().FirstOrDefaultAsync(w => w.Id == page.WikiFK, cancellationToken).ConfigureAwait(false);
            if (wiki is null || !wiki.IsSystemContent || WikiMirrorLayout.RootFor(wiki.SubjectKind, this._configuration) is not string root)
            {
                return;
            }

            string wikiFolder = WikiMirrorLayout.WikiFolder(root, wiki.SubjectId, wiki.Key, wiki.CultureCode);
            bool liveOk = await this.WriteLiveFileAsync(page, wikiFolder, cancellationToken).ConfigureAwait(false);

            WikiPageDraft? draft = await this._db.WikiPageDrafts.AsNoTracking().FirstOrDefaultAsync(d => d.WikiPageFK == pageId, cancellationToken).ConfigureAwait(false);
            bool? draftOk = null;
            if (draft is { IsOpen: true })
            {
                draftOk = await this.WriteDraftFileAsync(page, draft, wikiFolder, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                // A closed or missing draft must leave no file behind, so a restore cannot resurrect it.
                await this._files.DeleteAsync(WikiMirrorLayout.DraftFile(wikiFolder, pageId), cancellationToken).ConfigureAwait(false);
                draftOk = draft is null ? null : true;
            }

            await this.SaveStateAsync(page.Id, liveOk, draft?.Id, draftOk, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task SyncMediaAsync(Guid mediaId, CancellationToken cancellationToken = default)
        {
            if (!this.Active)
            {
                return;
            }

            WikiMedia? media = await this._db.WikiMedia.AsNoTracking().FirstOrDefaultAsync(m => m.Id == mediaId, cancellationToken).ConfigureAwait(false);
            if (media is null)
            {
                return;
            }

            Guid wikiId = media.WikiFK
                ?? await this._db.WikiPages.AsNoTracking().Where(p => p.Id == media.WikiPageFK).Select(p => p.WikiFK).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            Wiki? wiki = await this._db.Wikis.AsNoTracking().FirstOrDefaultAsync(w => w.Id == wikiId, cancellationToken).ConfigureAwait(false);
            if (wiki is null || !wiki.IsSystemContent || WikiMirrorLayout.RootFor(wiki.SubjectKind, this._configuration) is not string root)
            {
                return;
            }

            string wikiFolder = WikiMirrorLayout.WikiFolder(root, wiki.SubjectId, wiki.Key, wiki.CultureCode);
            string ownerFolder = media.WikiPageFK.HasValue ? WikiMirrorLayout.PageFolder(wikiFolder, media.WikiPageFK.Value) : wikiFolder;

            bool ok = await this.WriteMediaFilesAsync(media, ownerFolder, cancellationToken).ConfigureAwait(false);
            await this.SaveMediaStateAsync(media.Id, ok, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WikiMirrorSweepReport> SweepAsync(CancellationToken cancellationToken = default)
        {
            WikiMirrorSweepReport report = new WikiMirrorSweepReport { Available = this.Active };
            if (!report.Available)
            {
                return report;
            }

            List<Wiki> wikis = await this._db.Wikis.AsNoTracking().Where(w => w.IsSystemContent).ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (Wiki wiki in wikis)
            {
                if (WikiMirrorLayout.RootFor(wiki.SubjectKind, this._configuration) is not string root)
                {
                    continue;
                }

                string wikiFolder = WikiMirrorLayout.WikiFolder(root, wiki.SubjectId, wiki.Key, wiki.CultureCode);
                await this.WriteWikiFileAsync(wiki, root, cancellationToken).ConfigureAwait(false);

                List<WikiPage> pages = await this._db.WikiPages.AsNoTracking().Where(p => p.WikiFK == wiki.Id).ToListAsync(cancellationToken).ConfigureAwait(false);
                foreach (WikiPage page in pages)
                {
                    report.Checked++;
                    await this.SweepPageAsync(page, wikiFolder, report, cancellationToken).ConfigureAwait(false);
                }

                List<Guid> pending = await this._db.WikiMedia.AsNoTracking()
                    .Where(m => (m.WikiFK == wiki.Id || this._db.WikiPages.Any(p => p.Id == m.WikiPageFK && p.WikiFK == wiki.Id)) && m.MirrorState != WikiMirrorState.InSync)
                    .Select(m => m.Id)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
                foreach (Guid mediaId in pending)
                {
                    report.Checked++;
                    await this.SyncMediaAsync(mediaId, cancellationToken).ConfigureAwait(false);
                    WikiMirrorState state = await this._db.WikiMedia.AsNoTracking().Where(m => m.Id == mediaId).Select(m => m.MirrorState).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
                    if (state == WikiMirrorState.InSync)
                    {
                        report.Repaired++;
                    }
                    else
                    {
                        report.Pending++;
                        report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_MIRROR_MEDIA_PENDING", mediaId.ToString("D"), "The media file could not be written this time."));
                    }
                }
            }

            return report;
        }

        private async Task SweepPageAsync(WikiPage page, string wikiFolder, WikiMirrorSweepReport report, CancellationToken cancellationToken)
        {
            string currentPath = WikiMirrorLayout.CurrentFile(wikiFolder, page.Id);
            WikiFileReadResult read = await this._files.ReadTextAsync(currentPath, cancellationToken).ConfigureAwait(false);

            bool matches = read.Found
                && read.Content is not null
                && WikiMirrorCodec.TryParsePage(read.Content, out WikiMirrorPageDocument parsed, out _)
                && parsed.Id == page.Id
                && string.Equals(parsed.Path, page.Path, StringComparison.Ordinal)
                && string.Equals(WikiContentHasher.ComputeHash(parsed.Body), page.ContentHash, StringComparison.Ordinal);

            if (matches)
            {
                report.InSync++;
                if (page.MirrorState != WikiMirrorState.InSync)
                {
                    await this.SaveStateAsync(page.Id, true, null, null, cancellationToken).ConfigureAwait(false);
                }

                return;
            }

            if (read.Found && page.MirrorState == WikiMirrorState.InSync)
            {
                // The row was last verified in sync, so the difference came from the file side: someone changed it.
                // Do not overwrite another person's edit; report it for a person to decide.
                report.Conflicts++;
                report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_MIRROR_CONFLICT", currentPath, "The file differs from the database and was changed outside the app. It was not overwritten."));
                await this.SetPageStateAsync(page.Id, WikiMirrorState.Conflict, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (page.MirrorState == WikiMirrorState.Conflict)
            {
                report.Conflicts++;
                return;
            }

            await this.SyncPageAsync(page.Id, cancellationToken).ConfigureAwait(false);
            WikiMirrorState after = await this._db.WikiPages.AsNoTracking().Where(p => p.Id == page.Id).Select(p => p.MirrorState).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            if (after == WikiMirrorState.InSync)
            {
                report.Repaired++;
            }
            else
            {
                report.Pending++;
                report.Diagnostics.Add(new WikiMirrorDiagnostic("WIKI_MIRROR_PENDING", currentPath, "The file could not be written this time and stays pending."));
            }
        }

        private async Task WriteWikiFileAsync(Wiki wiki, string root, CancellationToken cancellationToken)
        {
            List<WikiMirrorGrant> grants = await this._db.WikiAcls.AsNoTracking()
                .Where(g => g.WikiFK == wiki.Id || (g.WikiPageFK != null && this._db.WikiPages.Any(p => p.Id == g.WikiPageFK && p.WikiFK == wiki.Id)))
                .Select(g => new WikiMirrorGrant
                {
                    Id = g.Id,
                    PermissionKey = g.PermissionKey,
                    PrincipalType = g.PrincipalType,
                    PrincipalId = g.PrincipalId,
                    PathPrefix = g.PathPrefix,
                    PageId = g.WikiPageFK,
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            WikiMirrorWikiDocument document = new WikiMirrorWikiDocument
            {
                Id = wiki.Id,
                SubjectKind = wiki.SubjectKind.ToString(),
                SubjectId = wiki.SubjectId,
                Key = wiki.Key,
                CultureCode = wiki.CultureCode,
                Title = wiki.Title,
                Description = wiki.Description,
                Enabled = wiki.Enabled,
                ReleaseMode = wiki.ReleaseMode.ToString(),
                RequiresReview = wiki.RequiresReview,
                Grants = grants,
            };

            string path = WikiMirrorLayout.WikiFile(WikiMirrorLayout.WikiFolder(root, wiki.SubjectId, wiki.Key, wiki.CultureCode));
            string text = WikiMirrorCodec.WriteWiki(document);
            await this.WriteVerifiedAsync(path, text, read => WikiMirrorCodec.TryParseWiki(read, out WikiMirrorWikiDocument back, out _) && back.Id == wiki.Id && back.Grants.Count == grants.Count, cancellationToken).ConfigureAwait(false);
        }

        private Task<bool> WriteLiveFileAsync(WikiPage page, string wikiFolder, CancellationToken cancellationToken)
        {
            WikiMirrorPageDocument document = new WikiMirrorPageDocument
            {
                Id = page.Id,
                WikiId = page.WikiFK,
                Path = page.Path,
                State = page.LifecycleState.ToString(),
                ReleasedOnUtc = page.ReleasedOnUtc,
                Format = page.ContentFormatKey,
                Title = page.Title,
                Description = page.Description,
                Body = page.Body,
            };

            return this.WriteVerifiedAsync(
                WikiMirrorLayout.CurrentFile(wikiFolder, page.Id),
                WikiMirrorCodec.WritePage(document),
                read => WikiMirrorCodec.TryParsePage(read, out WikiMirrorPageDocument back, out _)
                    && back.Id == page.Id
                    && string.Equals(back.Path, page.Path, StringComparison.Ordinal)
                    && string.Equals(WikiContentHasher.ComputeHash(back.Body), page.ContentHash, StringComparison.Ordinal),
                cancellationToken);
        }

        private Task<bool> WriteDraftFileAsync(WikiPage page, WikiPageDraft draft, string wikiFolder, CancellationToken cancellationToken)
        {
            WikiMirrorPageDocument document = new WikiMirrorPageDocument
            {
                Id = page.Id,
                WikiId = page.WikiFK,
                Path = page.Path,
                State = draft.LifecycleState.ToString(),
                DraftId = draft.Id,
                BasedOnContentHash = draft.BasedOnContentHash,
                Format = draft.ContentFormatKey,
                Title = draft.Title,
                Description = draft.Description,
                Body = draft.Body,
            };

            return this.WriteVerifiedAsync(
                WikiMirrorLayout.DraftFile(wikiFolder, page.Id),
                WikiMirrorCodec.WritePage(document),
                read => WikiMirrorCodec.TryParsePage(read, out WikiMirrorPageDocument back, out _)
                    && back.DraftId == draft.Id
                    && string.Equals(WikiContentHasher.ComputeHash(back.Body), draft.ContentHash, StringComparison.Ordinal),
                cancellationToken);
        }

        private async Task<bool> WriteMediaFilesAsync(WikiMedia media, string ownerFolder, CancellationToken cancellationToken)
        {
            string blobPath = WikiMediaBlobPathFactory.BuildBlobPath(media.BlobId, media.MediaType);
            byte[] bytes;
            try
            {
                await using Stream stream = await this._storage.DownloadAsync(StorageContainerType.Private, blobPath, cancellationToken).ConfigureAwait(false);
                using MemoryStream buffer = new MemoryStream();
                await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
                bytes = buffer.ToArray();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                this._logger.LogWarning("Wiki mirror could not read media {0} from storage: {1}", media.Id, exception.Message);
                return false;
            }

            if (bytes.LongLength > this._configuration.MirrorMaxMediaBytes)
            {
                this._logger.LogWarning("Wiki mirror skipped media {0}: {1} bytes exceeds the {2} byte limit.", media.Id, bytes.LongLength, this._configuration.MirrorMaxMediaBytes);
                return false;
            }

            WikiFileWriteResult written = await this._files.WriteBytesAsync(WikiMirrorLayout.MediaFile(ownerFolder, media.Id, media.MediaType), bytes, cancellationToken).ConfigureAwait(false);
            if (!written.Succeeded || !string.Equals(written.Sha256, media.ContentHash, StringComparison.OrdinalIgnoreCase))
            {
                this._logger.LogWarning("Wiki mirror wrote media {0} but its hash does not match the row; it stays pending.", media.Id);
                return false;
            }

            WikiMirrorMediaDocument sidecar = new WikiMirrorMediaDocument
            {
                Id = media.Id,
                MediaType = media.MediaType,
                ContentHash = media.ContentHash,
                Title = media.Title,
                Description = media.Description,
                SourceMediaId = media.SourceMediaFK,
            };

            return await this.WriteVerifiedAsync(
                WikiMirrorLayout.MediaSidecar(ownerFolder, media.Id),
                WikiMirrorCodec.WriteMedia(sidecar),
                read => WikiMirrorCodec.TryParseMedia(read, out WikiMirrorMediaDocument back, out _) && back.Id == media.Id,
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Writes a text file, reads it back, and accepts it only when the bytes match what was written and the
        /// content check passes. A failure is logged and returned as false, never thrown.
        /// </summary>
        private async Task<bool> WriteVerifiedAsync(
            string relativePath,
            string text,
            Func<string, bool> contentCheck,
            CancellationToken cancellationToken)
        {
            WikiFileWriteResult written = await this._files.WriteTextAsync(relativePath, text, cancellationToken).ConfigureAwait(false);
            if (!written.Succeeded)
            {
                this._logger.LogWarning("Wiki mirror could not write {0}: {1}", relativePath, written.Error ?? "unknown error");
                return false;
            }

            WikiFileReadResult read = await this._files.ReadTextAsync(relativePath, cancellationToken).ConfigureAwait(false);
            bool verified = read.Found
                && read.Content is not null
                && string.Equals(read.Sha256, written.Sha256, StringComparison.Ordinal)
                && contentCheck(read.Content);
            if (!verified)
            {
                this._logger.LogWarning("Wiki mirror read back {0} and it did not match what was written.", relativePath);
            }

            return verified;
        }

        private async Task SaveStateAsync(Guid pageId, bool liveOk, Guid? draftId, bool? draftOk, CancellationToken cancellationToken)
        {
            using IDisposable guard = WikiMirrorScope.Enter();
            DateTime now = DateTime.UtcNow;

            WikiPage? page = await this._db.WikiPages.FirstOrDefaultAsync(p => p.Id == pageId, cancellationToken).ConfigureAwait(false);
            if (page is not null)
            {
                page.MirrorState = liveOk ? WikiMirrorState.InSync : WikiMirrorState.Pending;
                page.MirrorVerifiedOnUtc = liveOk ? now : page.MirrorVerifiedOnUtc;
            }

            if (draftId.HasValue && draftOk.HasValue)
            {
                WikiPageDraft? draft = await this._db.WikiPageDrafts.FirstOrDefaultAsync(d => d.Id == draftId.Value, cancellationToken).ConfigureAwait(false);
                if (draft is not null)
                {
                    draft.MirrorState = draftOk.Value ? WikiMirrorState.InSync : WikiMirrorState.Pending;
                    draft.MirrorVerifiedOnUtc = draftOk.Value ? now : draft.MirrorVerifiedOnUtc;
                }
            }

            await this._db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        private async Task SetPageStateAsync(Guid pageId, WikiMirrorState state, CancellationToken cancellationToken)
        {
            using IDisposable guard = WikiMirrorScope.Enter();
            WikiPage? page = await this._db.WikiPages.FirstOrDefaultAsync(p => p.Id == pageId, cancellationToken).ConfigureAwait(false);
            if (page is not null)
            {
                page.MirrorState = state;
                await this._db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        private async Task SaveMediaStateAsync(Guid mediaId, bool ok, CancellationToken cancellationToken)
        {
            using IDisposable guard = WikiMirrorScope.Enter();
            WikiMedia? media = await this._db.WikiMedia.FirstOrDefaultAsync(m => m.Id == mediaId, cancellationToken).ConfigureAwait(false);
            if (media is not null)
            {
                media.MirrorState = ok ? WikiMirrorState.InSync : WikiMirrorState.Pending;
                await this._db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
