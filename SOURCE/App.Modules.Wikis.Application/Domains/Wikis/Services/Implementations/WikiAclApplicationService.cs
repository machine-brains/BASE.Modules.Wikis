using App.Modules.Sys.Application.Base;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
    /// <summary>
    /// Application service for wiki access grants, writable only by someone who may administer access.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: close the hole where the generic write routes skipped the wiki's own access rules (ADR-044
    /// decision 5). Granting access is itself a wiki permission, <c>AdministerAccess</c>, on the wiki or page the
    /// grant is scoped to.
    /// </para>
    /// <para>
    /// Constellation: Controller -> this service -> repository. Every create, update and state change first asks
    /// <see cref="IWikiAccessAuthorizationService"/>; an update is checked against both the grant's current scope
    /// and the scope it is being moved to. Invariant: a grant names exactly one of a wiki and a page, and nobody
    /// can write a grant for a scope they do not administer.
    /// </para>
    /// </remarks>
    internal class WikiAclApplicationService
        : CrustStateAppServiceBase<WikiAcl, WikiAclReadDto, WikiAclWriteDto, WikiAclWriteDto>,
          IWikiAclApplicationService
    {
        private readonly IWikiAccessAuthorizationService _accessAuthorizationService;

        public WikiAclApplicationService(
            ICrustStateRepository<WikiAcl> repository,
            IObjectMappingService mapper,
            IAppLogger logger,
            IWikiAccessAuthorizationService accessAuthorizationService)
            : base(repository, mapper, logger)
        {
            this._accessAuthorizationService = accessAuthorizationService
                ?? throw new ArgumentNullException(nameof(accessAuthorizationService));
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<WikiAclReadDto>?> GetForWikiAsync(
            Guid wikiId,
            CancellationToken cancellationToken = default)
        {
            if (!await this._accessAuthorizationService
                    .IsWikiPermittedAsync(wikiId, WikiPermissionsGroup.Permissions.AdministerAccess, cancellationToken)
                    .ConfigureAwait(false))
            {
                return null;
            }

            List<WikiAcl> grants = await this.Repository
                .Query()
                .Where(g => g.WikiFK == wikiId)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return grants
                .OrderBy(g => g.PathPrefix, StringComparer.Ordinal)
                .ThenBy(g => g.PermissionKey, StringComparer.Ordinal)
                .Select(grant => this.ObjectMappingService.Map<WikiAcl, WikiAclReadDto>(grant))
                .ToArray();
        }

        /// <inheritdoc />
        public override async Task<WikiAclReadDto> CreateAsync(
            WikiAclWriteDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await this.DemandAdministerAsync(dto.WikiFK, dto.WikiPageFK, dto.PathPrefix, cancellationToken).ConfigureAwait(false);
            return await base.CreateAsync(dto, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override async Task<WikiAclReadDto> UpdateAsync(
            Guid id,
            WikiAclWriteDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await this.DemandAdministerExistingAsync(id, cancellationToken).ConfigureAwait(false);
            await this.DemandAdministerAsync(dto.WikiFK, dto.WikiPageFK, dto.PathPrefix, cancellationToken).ConfigureAwait(false);
            return await base.UpdateAsync(id, dto, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override async Task TransitionStateAsync(
            Guid id,
            string state,
            CancellationToken cancellationToken = default)
        {
            await this.DemandAdministerExistingAsync(id, cancellationToken).ConfigureAwait(false);
            await base.TransitionStateAsync(id, state, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override async Task TransitionRecordStateAsync(
            Guid id,
            string recordState,
            CancellationToken cancellationToken = default)
        {
            await this.DemandAdministerExistingAsync(id, cancellationToken).ConfigureAwait(false);
            await base.TransitionRecordStateAsync(id, recordState, cancellationToken).ConfigureAwait(false);
        }

        private async Task DemandAdministerExistingAsync(Guid grantId, CancellationToken cancellationToken)
        {
            WikiAcl? existing = await this.Repository
                .QueryById(grantId)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            // An unknown grant is refused exactly like a forbidden one.
            if (existing is null)
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to administer access here.");
            }

            await this.DemandAdministerAsync(existing.WikiFK, existing.WikiPageFK, existing.PathPrefix, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Checks the caller may administer access at the grant's scope: the page, the namespace (for a prefix
        /// grant), or the whole wiki. A grant names exactly one of a wiki and a page; a prefix only goes with a wiki.
        /// </summary>
        private async Task DemandAdministerAsync(
            Guid? wikiId,
            Guid? wikiPageId,
            string? pathPrefix,
            CancellationToken cancellationToken)
        {
            if (wikiId.HasValue == wikiPageId.HasValue || (pathPrefix is not null && !wikiId.HasValue))
            {
                throw new ArgumentException("A grant must name exactly one of a wiki (optionally with a namespace) and a page.");
            }

            if (pathPrefix is not null
                && (!WikiPathRules.TryNormalisePath(pathPrefix, out string normalisedPrefix)
                    || !string.Equals(normalisedPrefix, pathPrefix, StringComparison.Ordinal)))
            {
                throw new ArgumentException("A namespace must be a normalised path without leading or trailing separators.");
            }

            bool permitted;
            if (wikiPageId.HasValue)
            {
                permitted = await this._accessAuthorizationService
                    .IsPagePermittedAsync(wikiPageId.Value, WikiPermissionsGroup.Permissions.AdministerAccess, cancellationToken)
                    .ConfigureAwait(false);
            }
            else if (pathPrefix is not null)
            {
                permitted = await this._accessAuthorizationService
                    .IsPathPermittedAsync(wikiId!.Value, pathPrefix, WikiPermissionsGroup.Permissions.AdministerAccess, cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                permitted = await this._accessAuthorizationService
                    .IsWikiPermittedAsync(wikiId!.Value, WikiPermissionsGroup.Permissions.AdministerAccess, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (!permitted)
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to administer access here.");
            }
        }
    }
}
