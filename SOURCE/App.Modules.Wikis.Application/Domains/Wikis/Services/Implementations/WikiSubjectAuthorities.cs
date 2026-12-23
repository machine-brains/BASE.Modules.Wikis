using App.Modules.Sys.Shared.Domains.Access.Services;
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
        private readonly IAccessCaller _caller;

        public PrincipalWikiSubjectAuthority(IAccessCaller caller)
        {
            this._caller = caller ?? throw new ArgumentNullException(nameof(caller));
        }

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
            // A principal is a Persona, never a login id.
            return this._caller.IsAuthenticated
                && subjectId != Guid.Empty
                && subjectId == this._caller.PersonaId;
        }
    }
}
