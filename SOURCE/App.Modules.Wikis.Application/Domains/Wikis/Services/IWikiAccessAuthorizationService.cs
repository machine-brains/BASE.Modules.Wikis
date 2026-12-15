using App.Modules.Sys.Shared.Domains.Application;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services
{
    /// <summary>
    /// Application-layer authorization service for the wiki domain's
    /// share-based access model.
    /// <para>
    /// <b>Where authorization lives:</b> the wiki domain does not use
    /// transport-level <c>[Authorize]</c> attributes. All access decisions are
    /// made here, in the Application layer, by evaluating the
    /// <see cref="Domain.Domains.Wikis.Entities.Implementations.WikiAcl"/>
    /// grants issued to the current principal (and the principal's groups and
    /// workspace), following the framework's share-based access pattern.
    /// </para>
    /// <para>
    /// <b>No content oracle:</b> resolvers and callers must treat a denied
    /// check the same whether the target does not exist or the reader simply
    /// cannot see it — never reveal existence of content the reader has no
    /// grant for.
    /// </para>
    /// </summary>
    public interface IWikiAccessAuthorizationService : IHasApplicationScopeService
    {
        /// <summary>
        /// Determines whether the current principal holds the given permission
        /// on the specified page, falling back to a wiki-wide grant when no
        /// page-scoped grant is present.
        /// </summary>
        /// <param name="wikiPageId">The page the permission is required on.</param>
        /// <param name="permissionKey">
        /// The required permission key, e.g.
        /// <see cref="Domain.Domains.Wikis.Permissions.WikiPermissionsGroup.Permissions.Read"/>.
        /// </param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>
        /// <c>true</c> when the current principal is granted the permission;
        /// otherwise <c>false</c>. Returns <c>false</c> (not throwing) when the
        /// page does not exist, so callers can collapse "missing" and "denied"
        /// into a single non-revealing result.
        /// </returns>
        Task<bool> IsPagePermittedAsync(
            Guid wikiPageId,
            string permissionKey,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Determines permission for a collection of pages in one governed
        /// application operation. A missing page is returned as denied, so
        /// callers do not learn whether an inaccessible page exists.
        /// </summary>
        /// <remarks>
        /// Objective: project per-page capabilities for a Browse tree without
        /// issuing one authorization query per row. Constellation:
        /// `WikiPageApplicationService -> IWikiAccessAuthorizationService ->
        /// IWikiPageRepository/IWikiAclRepository`. This service owns principal
        /// resolution and ACL matching; the caller owns only the resulting
        /// boolean capability. The result is advisory UI metadata: write
        /// operations must recheck the same permission at the application
        /// boundary. A second registry or client-side ACL evaluation was
        /// rejected because either would split authorization authority.
        /// </remarks>
        /// <param name="wikiPageIds">Page ids to evaluate.</param>
        /// <param name="permissionKey">The required Wiki permission key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A permission result for each requested id; missing ids map to <c>false</c>.</returns>
        Task<IReadOnlyDictionary<Guid, bool>> IsPagesPermittedAsync(
            IReadOnlyCollection<Guid> wikiPageIds,
            string permissionKey,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Whether the caller holds a permission for a path in a wiki, whether or not a page exists there yet. The
        /// namespaces above the path and the wiki decide, most specific first (page-less: used to create a page,
        /// to show the "create this page" invitation and to authorise a move).
        /// </summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="path">The page path.</param>
        /// <param name="permissionKey">The permission key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<bool> IsPathPermittedAsync(
            Guid wikiId,
            string path,
            string permissionKey,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Determines whether the current principal holds the given permission
        /// on the specified Wiki root. Only root-scoped grants participate;
        /// page-scoped grants do not grant the ability to create a top-level
        /// page.
        /// </summary>
        /// <param name="wikiId">The wiki root the permission is required on.</param>
        /// <param name="permissionKey">
        /// The required permission key, e.g.
        /// <see cref="Domain.Domains.Wikis.Permissions.WikiPermissionsGroup.Permissions.Author"/>.
        /// </param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>
        /// <c>true</c> when the current principal is granted the permission;
        /// otherwise <c>false</c>. Returns <c>false</c> (not throwing) when the
        /// wiki does not exist, so callers can collapse "missing" and "denied"
        /// into a single non-revealing result.
        /// </returns>
        Task<bool> IsWikiPermittedAsync(
            Guid wikiId,
            string permissionKey,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Determines permission for multiple Wiki roots in one governed
        /// operation, used to publish root-level capabilities without an ACL
        /// query for each client-list row.
        /// </summary>
        /// <remarks>
        /// Wiki-root capabilities are evaluated only from root-scoped grants;
        /// page-scoped grants cannot change the ability to create a top-level
        /// page. The resulting booleans are UI guidance, while each write still
        /// rechecks the permission through this service.
        /// </remarks>
        /// <param name="wikiIds">Wiki root ids to evaluate.</param>
        /// <param name="permissionKey">The required Wiki permission key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A permission result for each requested id; empty ids map to <c>false</c>.</returns>
        Task<IReadOnlyDictionary<Guid, bool>> IsWikisPermittedAsync(
            IReadOnlyCollection<Guid> wikiIds,
            string permissionKey,
            CancellationToken cancellationToken = default);
    }
}
