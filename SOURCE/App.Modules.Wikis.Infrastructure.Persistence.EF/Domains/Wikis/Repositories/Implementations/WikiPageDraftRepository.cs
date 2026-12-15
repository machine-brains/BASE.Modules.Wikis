using App.Modules.Sys.Infrastructure.Domains.Persistence.Relational.EF.Repositories.Implementations.Base;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using App.Modules.Wikis.Infrastructure.Persistence.EF;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Repositories.Implementations
{
    /// <summary>
    /// EF implementation of <see cref="IWikiPageDraftRepository"/>.
    /// </summary>
    /// <remarks>
    /// Objective: persistence access for page drafts. Constellation: <c>WikiPageApplicationService</c> reads and
    /// writes the single draft row of a page through this seam. Invariant: a draft row is never deleted; release
    /// and discard clear it and set <c>IsOpen</c> false, so the unique one-per-page index and logical deletion
    /// never conflict.
    /// </remarks>
    public class WikiPageDraftRepository : CrustStateRepositoryBase<WikiPageDraft>, IWikiPageDraftRepository
    {
        /// <summary>Initialises a new instance of the <see cref="WikiPageDraftRepository"/> class.</summary>
        /// <param name="logger">The application logger.</param>
        /// <param name="db">The Wikis module database context.</param>
        public WikiPageDraftRepository(IAppLogger logger, ModuleDbContext db)
            : base(logger, db)
        {
        }
    }
}
