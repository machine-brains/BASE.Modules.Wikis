using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories.Models.Implementations;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Repositories
{
    /// <summary>
    /// Repository seam for <see cref="WikiPage"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: persistence access for pages inside the canonical
    /// <c>Controller -> Application Service -> Repository -> DbContext</c> path, plus the one operation that must be
    /// transactional across rows: moving a page or a whole section to a new path.
    /// </para>
    /// <para>
    /// Constellation: <c>WikiPageApplicationService</c> is the only caller. Invariant: a move changes only
    /// <c>Path</c> and <c>Slug</c> (the page's identity is its GUID and nothing else moves), and it either renames
    /// every affected page or none.
    /// </para>
    /// </remarks>
    public interface IWikiPageRepository : ICrustStateRepository<WikiPage>
    {
        /// <summary>
        /// Renames a page and every page beneath it in one transaction.
        /// </summary>
        /// <param name="wikiId">The wiki the pages belong to.</param>
        /// <param name="fromPath">The current normalised path of the moved page.</param>
        /// <param name="toPath">The new normalised path.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The ids of the renamed pages, or null when the target path is already taken or the source does not exist.</returns>
        Task<IReadOnlyList<Guid>?> RenamePathPrefixAsync(
            Guid wikiId,
            string fromPath,
            string toPath,
            CancellationToken cancellationToken = default);

        /// <summary>Lists every earlier and current state of a page from temporal history, newest first.</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<WikiPageHistoryEntry>> ListHistoryAsync(
            Guid pageId,
            CancellationToken cancellationToken = default);

        /// <summary>Reads the state a page had at a moment, or null when it did not exist then.</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="asOfUtc">The moment (UTC).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiPageHistoryEntry?> GetAsOfAsync(
            Guid pageId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default);
    }
}
