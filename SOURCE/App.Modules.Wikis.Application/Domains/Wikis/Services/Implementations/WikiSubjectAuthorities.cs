using App.Modules.Sys.Application.Domains.Users.Context.Services;
using App.Modules.Sys.Shared.Domains.AccessControl.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
    /// <summary>
    /// Authority for wikis owned by a person: a person may create and administer their own wikis, nobody else's.
    /// </summary>
    /// <remarks>
    /// Objective: a person's wiki is theirs (ADR-044 decision 1). Constellation: selected by
    /// <see cref="WikiSubjectKind.Principal"/> through <see cref="IWikiSubjectAuthorityRegistry"/>. Invariant:
    /// the subject id must be the signed-in person; a person's wiki is never system content (it is not saved in
    /// two places).
    /// </remarks>
    internal sealed class PrincipalWikiSubjectAuthority : IWikiSubjectAuthority
    {
        private readonly IUserContextService _userContextService;

        public PrincipalWikiSubjectAuthority(IUserContextService userContextService)
        {
            this._userContextService = userContextService ?? throw new ArgumentNullException(nameof(userContextService));
        }

        /// <inheritdoc />
        public WikiSubjectKind Kind => WikiSubjectKind.Principal;

        /// <inheritdoc />
        public Task<bool> CanCreateWikiAsync(Guid subjectId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(this.IsSelf(subjectId));
        }

        /// <inheritdoc />
        public Task<bool> CanAdministerWikisAsync(Guid subjectId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(this.IsSelf(subjectId));
        }

        /// <inheritdoc />
        public Task<bool> IsSystemContentAsync(Guid subjectId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(false);
        }

        private bool IsSelf(Guid subjectId)
        {
            return this._userContextService.IsAuthenticated
                && subjectId != Guid.Empty
                && subjectId == this._userContextService.CurrentUserId;
        }
    }

    /// <summary>
    /// Authority for the platform's own wikis: only a platform administrator may create or administer them, and
    /// they are system content.
    /// </summary>
    /// <remarks>
    /// Objective: the help wiki and the other platform wikis belong to the App subject and are the wikis saved in
    /// two places. Constellation: selected by <see cref="WikiSubjectKind.App"/>; the subject id is the single
    /// <see cref="WikiSubjects.AppSubjectId"/>. Invariant: the system-content flag of a new App wiki comes from
    /// here, so a request cannot create one by asking for it.
    /// </remarks>
    internal sealed class AppWikiSubjectAuthority : IWikiSubjectAuthority
    {
        private readonly IUserContextService _userContextService;

        public AppWikiSubjectAuthority(IUserContextService userContextService)
        {
            this._userContextService = userContextService ?? throw new ArgumentNullException(nameof(userContextService));
        }

        /// <inheritdoc />
        public WikiSubjectKind Kind => WikiSubjectKind.App;

        /// <inheritdoc />
        public Task<bool> CanCreateWikiAsync(Guid subjectId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(this.IsPlatformAdministratorFor(subjectId));
        }

        /// <inheritdoc />
        public Task<bool> CanAdministerWikisAsync(Guid subjectId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(this.IsPlatformAdministratorFor(subjectId));
        }

        /// <inheritdoc />
        public Task<bool> IsSystemContentAsync(Guid subjectId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(true);
        }

        private bool IsPlatformAdministratorFor(Guid subjectId)
        {
            return subjectId == WikiSubjects.AppSubjectId
                && this._userContextService.IsAuthenticated
                && this._userContextService.IsInRole(AuthorizationPolicyNames.SystemAdmin);
        }
    }

    /// <summary>
    /// Supplies the <see cref="IWikiSubjectAuthority"/> of each subject kind.
    /// </summary>
    /// <remarks>
    /// Objective: several authorities selected by kind means a registry, not a direct call (BASE standing rule).
    /// Constellation: built once from every discovered authority, including those that live in other modules
    /// (Project, Module). Invariant: a kind with no registered authority returns null, and a caller treats that as
    /// "not permitted"; two authorities for one kind is a startup error, not a silent choice.
    /// </remarks>
    internal sealed class WikiSubjectAuthorityRegistry : IWikiSubjectAuthorityRegistry
    {
        private readonly IReadOnlyDictionary<WikiSubjectKind, IWikiSubjectAuthority> _authorities;

        public WikiSubjectAuthorityRegistry(IEnumerable<IWikiSubjectAuthority> authorities)
        {
            ArgumentNullException.ThrowIfNull(authorities);
            this._authorities = authorities.ToDictionary(a => a.Kind);
        }

        /// <inheritdoc />
        public IWikiSubjectAuthority? For(WikiSubjectKind kind)
        {
            return this._authorities.TryGetValue(kind, out IWikiSubjectAuthority? authority) ? authority : null;
        }
    }
}
