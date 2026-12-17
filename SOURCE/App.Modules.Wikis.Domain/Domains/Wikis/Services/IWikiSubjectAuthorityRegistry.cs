using App.Modules.Sys.Shared.Domains.Application;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>Supplies the <see cref="IWikiSubjectAuthority"/> of each subject kind.</summary>
    /// <remarks>Built once from the discovered authorities, so no caller filters an enumerable by hand.</remarks>
    public interface IWikiSubjectAuthorityRegistry : IHasApplicationScopeService
    {
        /// <summary>Gets the authority of a kind, or null when none is registered.</summary>
        /// <param name="kind">The subject kind.</param>
        IWikiSubjectAuthority? For(WikiSubjectKind kind);
    }
}
