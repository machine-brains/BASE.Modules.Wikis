using App.Modules.Sys.Application.Domains.Users.Context.Services;
using App.Modules.Sys.Shared.Domains.AccessControl.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations
{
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
