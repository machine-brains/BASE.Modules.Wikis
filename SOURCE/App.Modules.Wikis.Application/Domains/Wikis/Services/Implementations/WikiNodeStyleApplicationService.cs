using App.Modules.Sys.Application.Base;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
    /// <summary>
    /// Application service for per-section page styles (background image and contrast), writable only by a page's
    /// authors and readable only by its readers.
    /// </summary>
    /// <remarks>
    /// Objective: close the generic write routes that skipped the wiki's own access rules (ADR-044 decision 5).
    /// Constellation: Controller -> this service -> repository; <see cref="IWikiAccessAuthorizationService"/> decides.
    /// Invariant: a style is written only by someone who may author its page, and an unknown or forbidden page is
    /// refused the same way, so existence is not revealed.
    /// </remarks>
    internal class WikiNodeStyleApplicationService
        : CrustStateAppServiceBase<WikiNodeStyle, WikiNodeStyleReadDto, WikiNodeStyleWriteDto, WikiNodeStyleWriteDto>,
          IWikiNodeStyleApplicationService
    {
        private readonly IWikiAccessAuthorizationService _accessAuthorizationService;

        public WikiNodeStyleApplicationService(
            ICrustStateRepository<WikiNodeStyle> repository,
            IObjectMappingService mapper,
            IAppLogger logger,
            IWikiAccessAuthorizationService accessAuthorizationService)
            : base(repository, mapper, logger)
        {
            this._accessAuthorizationService = accessAuthorizationService
                ?? throw new ArgumentNullException(nameof(accessAuthorizationService));
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<WikiNodeStyleReadDto>> GetForPageAsync(
            Guid wikiPageId,
            CancellationToken cancellationToken = default)
        {
            if (!await this._accessAuthorizationService
                    .IsPagePermittedAsync(wikiPageId, WikiPermissionsGroup.Permissions.Read, cancellationToken)
                    .ConfigureAwait(false))
            {
                return Array.Empty<WikiNodeStyleReadDto>();
            }

            List<WikiNodeStyle> entities = await this.Repository
                .Query()
                .Where(x => x.WikiPageFK == wikiPageId)
                .OrderBy(x => x.SectionKey)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return entities
                .Select(entity => this.ObjectMappingService.Map<WikiNodeStyle, WikiNodeStyleReadDto>(entity))
                .ToList();
        }

        /// <inheritdoc />
        public override async Task<WikiNodeStyleReadDto> CreateAsync(
            WikiNodeStyleWriteDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await this.DemandAuthorAsync(dto.WikiPageFK, cancellationToken).ConfigureAwait(false);
            return await base.CreateAsync(dto, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override async Task<WikiNodeStyleReadDto> UpdateAsync(
            Guid id,
            WikiNodeStyleWriteDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await this.DemandAuthorExistingAsync(id, cancellationToken).ConfigureAwait(false);
            await this.DemandAuthorAsync(dto.WikiPageFK, cancellationToken).ConfigureAwait(false);
            return await base.UpdateAsync(id, dto, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override async Task TransitionStateAsync(
            Guid id,
            string state,
            CancellationToken cancellationToken = default)
        {
            await this.DemandAuthorExistingAsync(id, cancellationToken).ConfigureAwait(false);
            await base.TransitionStateAsync(id, state, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override async Task TransitionRecordStateAsync(
            Guid id,
            string recordState,
            CancellationToken cancellationToken = default)
        {
            await this.DemandAuthorExistingAsync(id, cancellationToken).ConfigureAwait(false);
            await base.TransitionRecordStateAsync(id, recordState, cancellationToken).ConfigureAwait(false);
        }

        private async Task DemandAuthorExistingAsync(Guid styleId, CancellationToken cancellationToken)
        {
            Guid pageId = await this.Repository
                .QueryById(styleId)
                .Select(x => x.WikiPageFK)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            await this.DemandAuthorAsync(pageId, cancellationToken).ConfigureAwait(false);
        }

        private async Task DemandAuthorAsync(Guid wikiPageId, CancellationToken cancellationToken)
        {
            if (wikiPageId == Guid.Empty
                || !await this._accessAuthorizationService
                    .IsPagePermittedAsync(wikiPageId, WikiPermissionsGroup.Permissions.Author, cancellationToken)
                    .ConfigureAwait(false))
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to author this page.");
            }
        }
    }
}
