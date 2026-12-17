using App.Modules.Sys.Application.Domains.Users.Context.Services;
using App.Modules.Sys.Shared.Domains.AccessControl.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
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
}
