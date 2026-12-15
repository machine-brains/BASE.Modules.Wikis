using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Repositories
{
    /// <summary>
    /// Repository seam for <see cref="WikiPageDraft"/>, the single working copy of a page.
    /// </summary>
    /// <remarks>
    /// Objective: persistence access for drafts inside the canonical
    /// <c>Controller -> Application Service -> Repository -> DbContext</c> path. Constellation: used by
    /// <c>WikiPageApplicationService</c> for save, submit for review, release and discard. Invariant: at most one
    /// draft per page (a unique index enforces it).
    /// </remarks>
    public interface IWikiPageDraftRepository : ICrustStateRepository<WikiPageDraft>
    {
    }
}
