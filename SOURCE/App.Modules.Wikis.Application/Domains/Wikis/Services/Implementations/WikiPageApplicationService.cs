using App.Modules.Sys.Application.Base;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Access.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories.Models.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
    /// <summary>
    /// Application service for wiki pages (ADR-044): the single write path for wiki text.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: keep "what readers see" (the live page, Released) apart from "what an author is working on"
    /// (the draft) and from "what it used to say" (the database's temporal history, which this service only
    /// reads). A save writes the live page or the draft according to the wiki's release mode; Release copies the
    /// draft to the live page; history needs no action.
    /// </para>
    /// <para>
    /// Constellation: Controller -> this service -> <see cref="IWikiPageRepository"/> and
    /// <see cref="IWikiPageDraftRepository"/> -> DbContext. Access is decided by
    /// <see cref="IWikiAccessAuthorizationService"/> (closed by default); the pure rules live in
    /// <see cref="WikiLifecycleRules"/>, <see cref="WikiPathRules"/> and <see cref="WikiContentHasher"/>.
    /// A system wiki's rows are marked <c>Pending</c> here and verified by the post-commit mirror handlers.
    /// </para>
    /// <para>
    /// Ownership: this service owns authorisation order, release-mode behaviour, conflict checks and the hash,
    /// which is always recomputed on the server. Invariants: a reader sees only Released text; a missing,
    /// unreleased and forbidden page are indistinguishable to a reader; release and discard change the page and
    /// its draft in one save; a draft row is never deleted, only closed. Rejected alternative: per-save version
    /// rows (history is the app-wide temporal history).
    /// </para>
    /// </remarks>
    internal class WikiPageApplicationService
        : CrustStateAppServiceBase<WikiPage, WikiPageReadDto, WikiPageWriteDto, WikiPageWriteDto>,
          IWikiPageApplicationService
    {
        private readonly IWikiRepository _wikiRepository;
        private readonly IWikiPageRepository _pageRepository;
        private readonly IWikiPageDraftRepository _draftRepository;
        private readonly WikiConfigurationsGroup _configuration;
        private readonly IWikiAccessAuthorizationService _accessAuthorizationService;
        private readonly IMembershipNameReader? _names;

        public WikiPageApplicationService(
            ICrustStateRepository<WikiPage> repository,
            IWikiPageRepository pageRepository,
            IWikiRepository wikiRepository,
            IWikiPageDraftRepository draftRepository,
            WikiConfigurationsGroup configuration,
            IWikiAccessAuthorizationService accessAuthorizationService,
            IObjectMappingService mapper,
            IAppLogger logger,
            IMembershipNameReader? names = null)
            : base(repository, mapper, logger)
        {
            this._pageRepository = pageRepository ?? throw new ArgumentNullException(nameof(pageRepository));
            this._wikiRepository = wikiRepository ?? throw new ArgumentNullException(nameof(wikiRepository));
            this._draftRepository = draftRepository ?? throw new ArgumentNullException(nameof(draftRepository));
            this._configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            this._accessAuthorizationService = accessAuthorizationService
                ?? throw new ArgumentNullException(nameof(accessAuthorizationService));
            this._names = names;
        }

        /// <inheritdoc />
        public async Task<WikiPageContentReadDto?> GetContentByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            WikiPage? page = await this.Repository
                .QueryById(id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (page is null || !await this.CanAsync(page.Id, WikiPermissionsGroup.Permissions.Read, cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return await this.ComposeContentAsync(page, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WikiPageContentReadDto?> GetContentByPathAsync(
            Guid wikiId,
            string path,
            CancellationToken cancellationToken = default)
        {
            if (!WikiPathRules.TryNormalisePath(path, out string canonicalPath))
            {
                return null;
            }

            WikiPage? page = await this.Repository
                .Query()
                .FirstOrDefaultAsync(p => p.WikiFK == wikiId && p.Path == canonicalPath, cancellationToken)
                .ConfigureAwait(false);

            if (page is null)
            {
                // No page yet (DokuWiki-style): the answer is an invitation to create it, but only when the namespace
                // is readable, so existence is never revealed to someone who cannot read it.
                if (!await this._accessAuthorizationService
                        .IsPathPermittedAsync(wikiId, canonicalPath, WikiPermissionsGroup.Permissions.Read, cancellationToken)
                        .ConfigureAwait(false))
                {
                    return null;
                }

                bool canCreate = await this._accessAuthorizationService
                    .IsPathPermittedAsync(wikiId, canonicalPath, WikiPermissionsGroup.Permissions.Author, cancellationToken)
                    .ConfigureAwait(false);
                return this.BlankProjection(wikiId, canonicalPath, canCreate);
            }

            if (!await this.CanAsync(page.Id, WikiPermissionsGroup.Permissions.Read, cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return await this.ComposeContentAsync(page, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<WikiPageReadDto>> GetPagesByWikiAsync(
            Guid wikiId,
            CancellationToken cancellationToken = default)
        {
            List<WikiPageReadDto> pages = await this.ObjectMappingService
                .ProjectTo<WikiPage, WikiPageReadDto>(
                    this.Repository.Query().Where(page => page.WikiFK == wikiId).OrderBy(page => page.Path))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            Guid[] pageIds = pages.Select(page => page.Id).ToArray();
            IReadOnlyDictionary<Guid, bool> readPermissions = await this._accessAuthorizationService
                .IsPagesPermittedAsync(pageIds, WikiPermissionsGroup.Permissions.Read, cancellationToken).ConfigureAwait(false);
            IReadOnlyDictionary<Guid, bool> authorPermissions = await this._accessAuthorizationService
                .IsPagesPermittedAsync(pageIds, WikiPermissionsGroup.Permissions.Author, cancellationToken).ConfigureAwait(false);

            List<Guid> openDrafts = await this._draftRepository
                .Query()
                .Where(d => d.IsOpen && pageIds.Contains(d.WikiPageFK))
                .Select(d => d.WikiPageFK)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            HashSet<Guid> pagesWithDraft = openDrafts.ToHashSet();

            List<WikiPageReadDto> visible = new List<WikiPageReadDto>();
            foreach (WikiPageReadDto page in pages)
            {
                bool canRead = readPermissions.TryGetValue(page.Id, out bool r) && r;
                bool canAuthor = authorPermissions.TryGetValue(page.Id, out bool a) && a;

                // A reader sees only Released pages; an author also sees pages not yet released and open drafts.
                if (!canRead || (!canAuthor && !WikiLifecycleRules.IsVisibleToReaders(page.LifecycleState)))
                {
                    continue;
                }

                page.CanAuthor = canAuthor;
                page.HasDraft = canAuthor && pagesWithDraft.Contains(page.Id);
                visible.Add(page);
            }

            return visible;
        }

        /// <inheritdoc />
        public async Task<WikiPageContentReadDto> SaveContentAsync(
            WikiPageContentWriteDto request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (!WikiPathRules.TryNormalisePath(request.Path, out string path))
            {
                throw new ArgumentException("The page path is not valid.", nameof(request));
            }

            Wiki wiki = await this.LoadWikiOrDenyAsync(request.WikiFK, cancellationToken).ConfigureAwait(false);

            // 1. Authorise before anything is written. Namespaces are logical folders: a new path needs author rights
            //    on its namespace (the most specific scope with a grant), whether or not a parent page exists.
            WikiPage? existing = await this.Repository
                .Query()
                .FirstOrDefaultAsync(p => p.WikiFK == wiki.Id && p.Path == path, cancellationToken)
                .ConfigureAwait(false);

            bool authorised;
            if (existing is null)
            {
                authorised = await this._accessAuthorizationService
                    .IsPathPermittedAsync(wiki.Id, path, WikiPermissionsGroup.Permissions.Author, cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                authorised = await this.CanAsync(existing.Id, WikiPermissionsGroup.Permissions.Author, cancellationToken).ConfigureAwait(false);
            }

            if (!authorised)
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to author content at this path.");
            }

            string format = string.IsNullOrWhiteSpace(request.ContentFormatKey)
                ? this._configuration.DefaultContentFormatKey
                : request.ContentFormatKey.Trim();
            string body = WikiContentHasher.Normalise(request.Body);
            string hash = WikiContentHasher.ComputeHash(body);
            WikiMirrorState mirrorState = MirrorStateFor(wiki);

            // 2. A new path creates the page. It starts unreleased (Draft) with no text; the text goes to the live
            //    page (Direct mode) or the draft (Draft mode) below.
            if (existing is null)
            {
                existing = await this.Repository.CreateAsync(
                        new WikiPage
                        {
                            WikiFK = wiki.Id,
                            Path = path,
                            Slug = WikiPathRules.DeriveSlug(path),
                            Title = request.Title,
                            Description = request.Description,
                            Enabled = true,
                            Body = string.Empty,
                            ContentFormatKey = format,
                            ContentHash = WikiContentHasher.ComputeHash(string.Empty),
                            LifecycleState = RecordLifecycleState.Draft,
                            MirrorState = mirrorState,
                        },
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            WikiPage page = await this.Repository.GetForUpdateAsync(existing.Id, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The page could not be re-read after it was created.");

            if (WikiLifecycleRules.SaveWritesLivePage(wiki.ReleaseMode))
            {
                // Direct mode: replace the live page. Refuse to overwrite a change the editor has not seen.
                if (!string.IsNullOrEmpty(request.ExpectedContentHash)
                    && page.LifecycleState == RecordLifecycleState.Released
                    && !string.Equals(request.ExpectedContentHash, page.ContentHash, StringComparison.Ordinal))
                {
                    throw new WikiEditConflictException("This page changed after you opened it. Reload it and apply your edit again.");
                }

                page.Title = request.Title;
                page.Description = request.Description;
                page.Slug = WikiPathRules.DeriveSlug(page.Path);
                page.Body = body;
                page.ContentFormatKey = format;
                page.ContentHash = hash;
                page.LifecycleState = WikiLifecycleRules.PageStateAfterDirectSave();
                page.ReleasedOnUtc = DateTime.UtcNow;
                page.MirrorState = mirrorState;
                page = await this.Repository.UpdateAsync(page, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                // Draft mode: the readers' page is untouched; the text goes to the single working copy.
                Guid draftId = await this._draftRepository
                    .Query()
                    .Where(d => d.WikiPageFK == page.Id)
                    .Select(d => d.Id)
                    .FirstOrDefaultAsync(cancellationToken)
                    .ConfigureAwait(false);

                WikiPageDraft? draft = draftId == Guid.Empty
                    ? null
                    : await this._draftRepository.GetForUpdateAsync(draftId, cancellationToken).ConfigureAwait(false);

                bool starting = draft is null || !draft.IsOpen;
                string basedOn = starting || draft is null ? page.ContentHash : draft.BasedOnContentHash;

                if (draft is null)
                {
                    draft = new WikiPageDraft { WikiPageFK = page.Id };
                    ApplyDraft(draft, request, body, format, hash, basedOn, mirrorState);
                    await this._draftRepository.CreateAsync(draft, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    ApplyDraft(draft, request, body, format, hash, basedOn, mirrorState);
                    await this._draftRepository.UpdateAsync(draft, cancellationToken).ConfigureAwait(false);
                }

                // A page that has never been released shows its working title in the tree.
                if (page.LifecycleState != RecordLifecycleState.Released)
                {
                    page.Title = request.Title;
                    page.Description = request.Description;
                    page = await this.Repository.UpdateAsync(page, cancellationToken).ConfigureAwait(false);
                }
            }

            return await this.ComposeContentAsync(page, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WikiPageContentReadDto> SubmitForReviewAsync(
            Guid pageId,
            CancellationToken cancellationToken = default)
        {
            (WikiPage page, Wiki wiki, WikiPageDraft draft) = await this.LoadOpenDraftOrDenyAsync(
                    pageId, WikiPermissionsGroup.Permissions.Author, cancellationToken)
                .ConfigureAwait(false);

            if (!WikiLifecycleRules.CanSubmitForReview(draft.LifecycleState, wiki.RequiresReview))
            {
                throw new InvalidOperationException("This draft cannot be submitted for review.");
            }

            draft.LifecycleState = RecordLifecycleState.ForReview;
            await this._draftRepository.UpdateAsync(draft, cancellationToken).ConfigureAwait(false);
            return await this.ComposeContentAsync(page, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WikiPageContentReadDto> ReleaseAsync(
            Guid pageId,
            bool force,
            CancellationToken cancellationToken = default)
        {
            (WikiPage page, Wiki wiki, WikiPageDraft draft) = await this.LoadOpenDraftOrDenyAsync(
                    pageId, WikiPermissionsGroup.Permissions.Release, cancellationToken)
                .ConfigureAwait(false);

            if (!WikiLifecycleRules.CanRelease(draft.LifecycleState, wiki.RequiresReview))
            {
                throw new InvalidOperationException("This draft has not been through review, so it cannot be released.");
            }

            if (!force && WikiLifecycleRules.IsDraftStale(draft.BasedOnContentHash, page.ContentHash))
            {
                throw new WikiEditConflictException("The live page changed after this draft was started. Review the change, or release anyway.");
            }

            // Copy the draft over the live page and close the draft. Both are tracked by the same context, so the
            // single save below commits them together or not at all.
            WikiMirrorState mirrorState = MirrorStateFor(wiki);
            page.Title = draft.Title;
            page.Description = draft.Description;
            page.Body = draft.Body;
            page.ContentFormatKey = draft.ContentFormatKey;
            page.ContentHash = draft.ContentHash;
            page.LifecycleState = RecordLifecycleState.Released;
            page.ReleasedOnUtc = DateTime.UtcNow;
            page.MirrorState = mirrorState;
            CloseDraft(draft, mirrorState);

            page = await this.Repository.UpdateAsync(page, cancellationToken).ConfigureAwait(false);
            return await this.ComposeContentAsync(page, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WikiPageContentReadDto> DiscardDraftAsync(
            Guid pageId,
            CancellationToken cancellationToken = default)
        {
            (WikiPage page, Wiki wiki, WikiPageDraft draft) = await this.LoadOpenDraftOrDenyAsync(
                    pageId, WikiPermissionsGroup.Permissions.Author, cancellationToken)
                .ConfigureAwait(false);

            CloseDraft(draft, MirrorStateFor(wiki));
            await this._draftRepository.UpdateAsync(draft, cancellationToken).ConfigureAwait(false);
            return await this.ComposeContentAsync(page, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> MoveAsync(
            WikiPageMoveRequestDto request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (!WikiPathRules.TryNormalisePath(request.FromPath, out string from)
                || !WikiPathRules.TryNormalisePath(request.ToPath, out string to))
            {
                throw new ArgumentException("A page path is not valid.", nameof(request));
            }

            WikiPage? source = await this.Repository
                .Query()
                .FirstOrDefaultAsync(p => p.WikiFK == request.WikiFK && p.Path == from, cancellationToken)
                .ConfigureAwait(false);

            if (source is null || !await this.CanAsync(source.Id, WikiPermissionsGroup.Permissions.Author, cancellationToken).ConfigureAwait(false))
            {
                return false;
            }

            if (string.Equals(from, to, StringComparison.Ordinal) || to.StartsWith(from + "/", StringComparison.Ordinal))
            {
                return false;
            }

            if (!await this._accessAuthorizationService
                    .IsPathPermittedAsync(request.WikiFK, to, WikiPermissionsGroup.Permissions.Author, cancellationToken)
                    .ConfigureAwait(false))
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to author content at the target path.");
            }

            IReadOnlyList<Guid>? moved = await this._pageRepository
                .RenamePathPrefixAsync(request.WikiFK, from, to, cancellationToken)
                .ConfigureAwait(false);
            return moved is not null;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<WikiPageHistoryEntryDto>?> GetHistoryAsync(
            Guid pageId,
            CancellationToken cancellationToken = default)
        {
            if (!await this.CanAsync(pageId, WikiPermissionsGroup.Permissions.Author, cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            IReadOnlyList<WikiPageHistoryEntry> entries = await this._pageRepository
                .ListHistoryAsync(pageId, cancellationToken)
                .ConfigureAwait(false);
            List<Guid> authors = entries
                .Select(entry => Guid.TryParse(entry.ModifiedByPrincipalId, out Guid author) ? author : Guid.Empty)
                .Where(author => author != Guid.Empty)
                .Distinct()
                .ToList();
            IReadOnlyDictionary<Guid, string> names = this._names is null || authors.Count == 0
                ? new Dictionary<Guid, string>()
                : await this._names.NamesAsync(authors, null, cancellationToken).ConfigureAwait(false);
            return entries
                .Select(entry =>
                {
                    WikiPageHistoryEntryDto dto = this.ObjectMappingService.Map<WikiPageHistoryEntry, WikiPageHistoryEntryDto>(entry);
                    if (Guid.TryParse(entry.ModifiedByPrincipalId, out Guid author))
                    {
                        dto.ModifiedByName = names.GetValueOrDefault(author) ?? "Former member";
                    }

                    return dto;
                })
                .ToArray();
        }

        /// <inheritdoc />
        public async Task<WikiPageContentReadDto?> RestoreFromHistoryAsync(
            Guid pageId,
            DateTime validFromUtc,
            CancellationToken cancellationToken = default)
        {
            if (!await this.CanAsync(pageId, WikiPermissionsGroup.Permissions.Author, cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            WikiPage? page = await this.Repository.QueryById(pageId).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            WikiPageHistoryEntry? entry = await this._pageRepository
                .GetAsOfAsync(pageId, validFromUtc, cancellationToken)
                .ConfigureAwait(false);

            if (page is null || entry is null)
            {
                return null;
            }

            // Restoring never writes the history table: the old text is saved as the new current state through the
            // ordinary save path, so mode, access, hash and mirror rules all apply.
            return await this.SaveContentAsync(
                    new WikiPageContentWriteDto
                    {
                        WikiFK = page.WikiFK,
                        Path = page.Path,
                        Title = entry.Title,
                        Description = entry.Description,
                        Body = entry.Body,
                        ContentFormatKey = entry.ContentFormatKey,
                    },
                    cancellationToken)
                .ConfigureAwait(false);
        }

        private static WikiMirrorState MirrorStateFor(Wiki wiki)
        {
            return wiki.IsSystemContent ? WikiMirrorState.Pending : WikiMirrorState.NotMirrored;
        }

        private static void ApplyDraft(
            WikiPageDraft draft,
            WikiPageContentWriteDto request,
            string body,
            string format,
            string hash,
            string basedOn,
            WikiMirrorState mirrorState)
        {
            draft.IsOpen = true;
            draft.Title = request.Title;
            draft.Description = request.Description;
            draft.Body = body;
            draft.ContentFormatKey = format;
            draft.ContentHash = hash;
            draft.BasedOnContentHash = basedOn;
            draft.LifecycleState = RecordLifecycleState.Draft;
            draft.MirrorState = mirrorState;
        }

        private static void CloseDraft(WikiPageDraft draft, WikiMirrorState mirrorState)
        {
            draft.IsOpen = false;
            draft.Title = string.Empty;
            draft.Description = string.Empty;
            draft.Body = string.Empty;
            draft.ContentHash = string.Empty;
            draft.BasedOnContentHash = string.Empty;
            draft.LifecycleState = RecordLifecycleState.Draft;
            draft.MirrorState = mirrorState;
        }

        private Task<bool> CanAsync(Guid pageId, string permissionKey, CancellationToken cancellationToken)
        {
            return this._accessAuthorizationService.IsPagePermittedAsync(pageId, permissionKey, cancellationToken);
        }

        /// <summary>
        /// Loads an enabled wiki, or denies. An unknown and a disabled wiki give the same refusal so a caller
        /// cannot tell them apart.
        /// </summary>
        private async Task<Wiki> LoadWikiOrDenyAsync(Guid wikiId, CancellationToken cancellationToken)
        {
            Wiki? wiki = await this._wikiRepository
                .QueryById(wikiId)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (wiki is null || !wiki.Enabled)
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to author content at this path.");
            }

            return wiki;
        }

        private async Task<(WikiPage Page, Wiki Wiki, WikiPageDraft Draft)> LoadOpenDraftOrDenyAsync(
            Guid pageId,
            string permissionKey,
            CancellationToken cancellationToken)
        {
            if (!await this.CanAsync(pageId, permissionKey, cancellationToken).ConfigureAwait(false))
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to do this on this page.");
            }

            WikiPage page = await this.Repository.GetForUpdateAsync(pageId, cancellationToken).ConfigureAwait(false)
                ?? throw new UnauthorizedAccessException("The current principal is not permitted to do this on this page.");
            Wiki wiki = await this.LoadWikiOrDenyAsync(page.WikiFK, cancellationToken).ConfigureAwait(false);

            Guid draftId = await this._draftRepository
                .Query()
                .Where(d => d.WikiPageFK == pageId && d.IsOpen)
                .Select(d => d.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            WikiPageDraft? draft = draftId == Guid.Empty
                ? null
                : await this._draftRepository.GetForUpdateAsync(draftId, cancellationToken).ConfigureAwait(false);

            if (draft is null)
            {
                throw new InvalidOperationException("This page has no open draft.");
            }

            return (page, wiki, draft);
        }

        private WikiPageContentReadDto BlankProjection(Guid wikiId, string path, bool canAuthor)
        {
            return new WikiPageContentReadDto
            {
                Id = Guid.Empty,
                WikiFK = wikiId,
                Path = path,
                Slug = WikiPathRules.DeriveSlug(path),
                ContentFormatKey = this._configuration.DefaultContentFormatKey,
                HasContent = false,
                CanAuthor = canAuthor,
                LifecycleState = RecordLifecycleState.Draft,
            };
        }

        private async Task<WikiPageContentReadDto> ComposeContentAsync(WikiPage page, CancellationToken cancellationToken)
        {
            bool canAuthor = await this.CanAsync(page.Id, WikiPermissionsGroup.Permissions.Author, cancellationToken).ConfigureAwait(false);

            // A reader of a page that is not yet released gets exactly what a missing page gives: no existence leak.
            if (!canAuthor && !WikiLifecycleRules.IsVisibleToReaders(page.LifecycleState))
            {
                return this.BlankProjection(page.WikiFK, page.Path, canAuthor: false);
            }

            WikiPageContentReadDto dto = this.ObjectMappingService.Map<WikiPage, WikiPageContentReadDto>(page);
            dto.CanAuthor = canAuthor;
            dto.HasContent = !string.IsNullOrWhiteSpace(page.Body);

            if (!canAuthor)
            {
                return dto;
            }

            WikiPageDraft? draft = await this._draftRepository
                .Query()
                .FirstOrDefaultAsync(d => d.WikiPageFK == page.Id && d.IsOpen, cancellationToken)
                .ConfigureAwait(false);

            if (draft is null)
            {
                return dto;
            }

            bool requiresReview = await this._wikiRepository
                .QueryById(page.WikiFK)
                .Select(w => w.RequiresReview)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
            bool canRelease = await this.CanAsync(page.Id, WikiPermissionsGroup.Permissions.Release, cancellationToken).ConfigureAwait(false);

            dto.HasDraft = true;
            dto.IsDraft = true;
            dto.Title = draft.Title;
            dto.Description = draft.Description;
            dto.Body = draft.Body;
            dto.ContentFormatKey = draft.ContentFormatKey;
            dto.ContentHash = draft.ContentHash;
            dto.HasContent = !string.IsNullOrWhiteSpace(draft.Body);
            dto.DraftLifecycleState = draft.LifecycleState;
            dto.IsDraftStale = WikiLifecycleRules.IsDraftStale(draft.BasedOnContentHash, page.ContentHash);
            dto.CanSubmitForReview = WikiLifecycleRules.CanSubmitForReview(draft.LifecycleState, requiresReview);
            dto.CanRelease = canRelease && WikiLifecycleRules.CanRelease(draft.LifecycleState, requiresReview);
            return dto;
        }
    }
}
