using App.Modules.Sys.Application.Base;
using App.Modules.Sys.Application.Domains.Users.Context.Services;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.AccessControl.Models.Enums;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
    /// <summary>
    /// Application service for wikis: listing the ones a person may read, resolving a language, and creating a
    /// wiki for a subject.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: a wiki belongs to a subject (a person, a project, the App or a module) and a subject may own
    /// many (ADR-044 decision 1). Creation therefore goes through one door, <see cref="EnsureAsync"/>, which asks
    /// the subject's <see cref="IWikiSubjectAuthority"/> who may create and whether the wiki is system content.
    /// There is no general write route for wikis.
    /// </para>
    /// <para>
    /// Constellation: Controller -> this service -> <see cref="IWikiRepository"/>; grants are written through
    /// <see cref="IWikiAclRepository"/> so the creator is not locked out of a closed-by-default wiki. Pages are
    /// <see cref="IWikiPageApplicationService"/>'s. Ownership: the service owns the immutable address of a wiki
    /// (subject kind, subject, key, language) and the rule that the system-content flag comes only from the
    /// authority. Invariant: a request can never set <c>IsSystemContent</c>; an existing wiki is returned, never
    /// changed, by a repeated ensure.
    /// </para>
    /// </remarks>
    internal class WikiApplicationService
        : CrustStateAppServiceBase<Wiki, WikiReadDto, WikiWriteDto, WikiWriteDto>,
          IWikiApplicationService
    {
        private static readonly string[] CreatorPermissions =
        {
            WikiPermissionsGroup.Permissions.Read,
            WikiPermissionsGroup.Permissions.Author,
            WikiPermissionsGroup.Permissions.Release,
            WikiPermissionsGroup.Permissions.ManageMedia,
            WikiPermissionsGroup.Permissions.AdministerAccess,
        };

        private readonly WikiConfigurationsGroup _configuration;
        private readonly IWikiAccessAuthorizationService _accessAuthorizationService;
        private readonly IWikiSubjectAuthorityRegistry _authorityRegistry;
        private readonly IWikiAclRepository _aclRepository;
        private readonly IUserContextService _userContextService;

        public WikiApplicationService(
            ICrustStateRepository<Wiki> repository,
            IObjectMappingService mapper,
            WikiConfigurationsGroup configuration,
            IWikiAccessAuthorizationService accessAuthorizationService,
            IWikiSubjectAuthorityRegistry authorityRegistry,
            IWikiAclRepository aclRepository,
            IUserContextService userContextService,
            IAppLogger logger)
            : base(repository, mapper, logger)
        {
            this._configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            this._accessAuthorizationService = accessAuthorizationService
                ?? throw new ArgumentNullException(nameof(accessAuthorizationService));
            this._authorityRegistry = authorityRegistry ?? throw new ArgumentNullException(nameof(authorityRegistry));
            this._aclRepository = aclRepository ?? throw new ArgumentNullException(nameof(aclRepository));
            this._userContextService = userContextService ?? throw new ArgumentNullException(nameof(userContextService));
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<WikiClientRootReadDto>> GetClientRootsAsync(
            CancellationToken cancellationToken = default)
        {
            List<WikiClientRootReadDto> roots = await this.ObjectMappingService
                .ProjectTo<Wiki, WikiClientRootReadDto>(
                    this.Repository.Query().OrderBy(wiki => wiki.Key).ThenBy(wiki => wiki.CultureCode))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            await this.FillRightsAsync(roots, cancellationToken).ConfigureAwait(false);
            return roots.Where(root => root.CanRead).ToArray();
        }

        /// <inheritdoc />
        public async Task<WikiClientRootReadDto?> ResolveAsync(
            WikiSubjectKind subjectKind,
            Guid subjectId,
            string key,
            string? requestedCultureCode,
            CancellationToken cancellationToken = default)
        {
            List<WikiClientRootReadDto> family = await this.ObjectMappingService
                .ProjectTo<Wiki, WikiClientRootReadDto>(
                    this.Repository.Query().Where(w => w.SubjectKind == subjectKind && w.SubjectId == subjectId && w.Key == key && w.Enabled))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            await this.FillRightsAsync(family, cancellationToken).ConfigureAwait(false);
            List<WikiClientRootReadDto> readable = family.Where(w => w.CanRead).ToList();
            if (readable.Count == 0)
            {
                return null;
            }

            WikiCultureResolver.Resolution resolution = WikiCultureResolver.Resolve(
                readable.Select(w => w.CultureCode).ToArray(),
                requestedCultureCode,
                preferred: null,
                workspaceDefault: null,
                this._configuration.SystemDefaultCultureCode);

            WikiClientRootReadDto? chosen = readable.FirstOrDefault(
                w => string.Equals(w.CultureCode, resolution.CultureCode, StringComparison.OrdinalIgnoreCase));
            if (chosen is not null)
            {
                chosen.IsCultureFallback = resolution.IsFallback;
            }

            return chosen;
        }

        /// <inheritdoc />
        public async Task<WikiClientRootReadDto> EnsureAsync(
            WikiEnsureRequestDto request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            string culture = string.IsNullOrWhiteSpace(request.CultureCode)
                ? WikiDomainConstants.NeutralCultureCode
                : request.CultureCode.Trim();

            if (!Enum.IsDefined(request.SubjectKind)
                || request.SubjectId == Guid.Empty
                || !WikiPathRules.IsValidKey(request.Key)
                || !WikiPathRules.IsValidCulture(culture)
                || !Enum.IsDefined(request.ReleaseMode))
            {
                throw new ArgumentException("The wiki request is not valid.", nameof(request));
            }

            IWikiSubjectAuthority authority = this._authorityRegistry.For(request.SubjectKind)
                ?? throw new UnauthorizedAccessException("The current principal is not permitted to create a wiki for this subject.");

            if (!await authority.CanCreateWikiAsync(request.SubjectId, cancellationToken).ConfigureAwait(false))
            {
                throw new UnauthorizedAccessException("The current principal is not permitted to create a wiki for this subject.");
            }

            Wiki? existing = await this.Repository
                .Query()
                .FirstOrDefaultAsync(
                    w => w.SubjectKind == request.SubjectKind
                        && w.SubjectId == request.SubjectId
                        && w.Key == request.Key
                        && w.CultureCode == culture,
                    cancellationToken)
                .ConfigureAwait(false);

            Wiki wiki = existing ?? await this.CreateWikiAsync(request, culture, authority, cancellationToken).ConfigureAwait(false);

            WikiClientRootReadDto dto = this.ObjectMappingService.Map<Wiki, WikiClientRootReadDto>(wiki);
            await this.FillRightsAsync(new[] { dto }, cancellationToken).ConfigureAwait(false);
            return dto;
        }

        /// <inheritdoc />
        public WikiClientConfigReadDto GetClientConfig()
        {
            return this.ObjectMappingService.Map<WikiConfigurationsGroup, WikiClientConfigReadDto>(
                this._configuration);
        }

        private async Task<Wiki> CreateWikiAsync(
            WikiEnsureRequestDto request,
            string culture,
            IWikiSubjectAuthority authority,
            CancellationToken cancellationToken)
        {
            // The system-content flag comes from the subject's authority (system code), never from the request.
            bool isSystemContent = await authority.IsSystemContentAsync(request.SubjectId, cancellationToken).ConfigureAwait(false);

            Wiki wiki = await this.Repository.CreateAsync(
                    new Wiki
                    {
                        SubjectKind = request.SubjectKind,
                        SubjectId = request.SubjectId,
                        CultureCode = culture,
                        Key = request.Key,
                        Title = string.IsNullOrWhiteSpace(request.Title) ? request.Key : request.Title,
                        Description = request.Description,
                        Enabled = true,
                        ReleaseMode = request.ReleaseMode,
                        RequiresReview = false,
                        IsSystemContent = isSystemContent,
                    },
                    cancellationToken)
                .ConfigureAwait(false);

            // Access is closed by default, so the creator is granted what a wiki's owner needs, as data.
            if (this._userContextService.IsAuthenticated)
            {
                foreach (string permissionKey in CreatorPermissions)
                {
                    await this._aclRepository.CreateAsync(
                            new WikiAcl
                            {
                                WikiFK = wiki.Id,
                                PrincipalId = this._userContextService.CurrentUserId,
                                PrincipalType = (int)PrincipalType.Persona,
                                PermissionKey = permissionKey,
                            },
                            cancellationToken)
                        .ConfigureAwait(false);
                }
            }

            return wiki;
        }

        private async Task FillRightsAsync(IReadOnlyCollection<WikiClientRootReadDto> wikis, CancellationToken cancellationToken)
        {
            Guid[] wikiIds = wikis.Select(w => w.Id).ToArray();
            IReadOnlyDictionary<Guid, bool> read = await this._accessAuthorizationService
                .IsWikisPermittedAsync(wikiIds, WikiPermissionsGroup.Permissions.Read, cancellationToken).ConfigureAwait(false);
            IReadOnlyDictionary<Guid, bool> author = await this._accessAuthorizationService
                .IsWikisPermittedAsync(wikiIds, WikiPermissionsGroup.Permissions.Author, cancellationToken).ConfigureAwait(false);
            IReadOnlyDictionary<Guid, bool> release = await this._accessAuthorizationService
                .IsWikisPermittedAsync(wikiIds, WikiPermissionsGroup.Permissions.Release, cancellationToken).ConfigureAwait(false);

            foreach (WikiClientRootReadDto wiki in wikis)
            {
                wiki.CanRead = read.TryGetValue(wiki.Id, out bool r) && r;
                wiki.CanAuthor = author.TryGetValue(wiki.Id, out bool a) && a;
                wiki.CanRelease = release.TryGetValue(wiki.Id, out bool l) && l;
            }
        }
    }
}
