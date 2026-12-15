using App.Modules.Sys.Shared.Domains.Application;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services
{
    /// <summary>
    /// Application service for wiki access grants: writable and readable only by someone who may administer access.
    /// </summary>
    /// <remarks>
    /// Objective: grants are authorisation rows and are never handed out freely (BASE security instruction).
    /// Constellation: writes go through the inherited create, update and state routes, each demanding
    /// <c>AdministerAccess</c> at the grant's scope; reads go through <see cref="GetForWikiAsync"/> only, which lists the
    /// grants of one wiki for someone who administers it. Invariant: the unrestricted query routes of the CRUD base
    /// are not exposed by the controller.
    /// </remarks>
    public interface IWikiAclApplicationService
        : ICrudStateAppService<WikiAclReadDto, WikiAclWriteDto, WikiAclWriteDto>
    {
        /// <summary>
        /// Lists the grants of a wiki (wiki-wide and namespace scopes), or null when the caller may not
        /// administer access to it.
        /// </summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<WikiAclReadDto>?> GetForWikiAsync(Guid wikiId, CancellationToken cancellationToken = default);
    }
}
