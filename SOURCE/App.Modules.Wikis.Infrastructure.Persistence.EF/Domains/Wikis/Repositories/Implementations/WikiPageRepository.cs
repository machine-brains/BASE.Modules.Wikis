using App.Modules.Sys.Infrastructure.Domains.Persistence.Relational.EF.Repositories.Implementations.Base;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Relational.Constants.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories.Models.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using App.Modules.Wikis.Infrastructure.Persistence.EF;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Repositories.Implementations
{
    /// <summary>
    /// EF implementation of <see cref="IWikiPageRepository"/>.
    /// </summary>
    /// <remarks>
    /// Objective: persistence access for pages plus the one transactional operation, moving a page or a whole
    /// section to a new path. Constellation: <c>WikiPageApplicationService.MoveAsync</c> is the only caller of
    /// <see cref="RenamePathPrefixAsync"/>. Invariant: a move changes only <c>Path</c> and <c>Slug</c>; every
    /// affected page is renamed in a single save or none is, and a move never overwrites an existing page.
    /// </remarks>
    public class WikiPageRepository : CrustStateRepositoryBase<WikiPage>, IWikiPageRepository
    {
        /// <summary>Initialises a new instance of the <see cref="WikiPageRepository"/> class.</summary>
        /// <param name="logger">The application logger.</param>
        /// <param name="db">The Wikis module database context.</param>
        public WikiPageRepository(IAppLogger logger, ModuleDbContext db)
            : base(logger, db)
        {
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Guid>?> RenamePathPrefixAsync(
            Guid wikiId,
            string fromPath,
            string toPath,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fromPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(toPath);

            string prefix = fromPath + "/";
            List<WikiPage> affected = await this.DbContext.Set<WikiPage>()
                .Where(p => p.WikiFK == wikiId && (p.Path == fromPath || p.Path.StartsWith(prefix)))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (affected.Count == 0)
            {
                return null;
            }

            string newPrefix = toPath + "/";
            List<string> targets = affected
                .Select(p => p.Path == fromPath ? toPath : newPrefix + p.Path[prefix.Length..])
                .ToList();

            List<Guid> affectedIds = affected.Select(a => a.Id).ToList();
            bool collides = await this.DbContext.Set<WikiPage>()
                .AnyAsync(
                    p => p.WikiFK == wikiId
                        && targets.Contains(p.Path)
                        && !affectedIds.Contains(p.Id),
                    cancellationToken)
                .ConfigureAwait(false);

            if (collides)
            {
                return null;
            }

            for (int i = 0; i < affected.Count; i++)
            {
                affected[i].Path = targets[i];
                affected[i].Slug = WikiPathRules.DeriveSlug(targets[i]);
            }

            await this.DbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return affected.Select(p => p.Id).ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<WikiPageHistoryEntry>> ListHistoryAsync(
            Guid pageId,
            CancellationToken cancellationToken = default)
        {
            return await this.DbContext.Set<WikiPage>()
                .TemporalAll()
                .Where(p => p.Id == pageId)
                .OrderByDescending(p => EF.Property<DateTime>(p, DefaultDbSchemaFieldNameConstants.TemporalTableConstants.SysStartTimeColumn))
                .Select(p => new WikiPageHistoryEntry
                {
                    ValidFromUtc = EF.Property<DateTime>(p, DefaultDbSchemaFieldNameConstants.TemporalTableConstants.SysStartTimeColumn),
                    ValidToUtc = EF.Property<DateTime>(p, DefaultDbSchemaFieldNameConstants.TemporalTableConstants.SysEndTimeColumn),
                    Title = p.Title,
                    Description = p.Description,
                    Body = p.Body,
                    ContentFormatKey = p.ContentFormatKey,
                    ContentHash = p.ContentHash,
                    LifecycleState = p.LifecycleState,
                    ModifiedByPrincipalId = p.LastModifiedByPrincipalId,
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WikiPageHistoryEntry?> GetAsOfAsync(
            Guid pageId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default)
        {
            return await this.DbContext.Set<WikiPage>()
                .TemporalAsOf(asOfUtc)
                .Where(p => p.Id == pageId)
                .Select(p => new WikiPageHistoryEntry
                {
                    ValidFromUtc = EF.Property<DateTime>(p, DefaultDbSchemaFieldNameConstants.TemporalTableConstants.SysStartTimeColumn),
                    ValidToUtc = EF.Property<DateTime>(p, DefaultDbSchemaFieldNameConstants.TemporalTableConstants.SysEndTimeColumn),
                    Title = p.Title,
                    Description = p.Description,
                    Body = p.Body,
                    ContentFormatKey = p.ContentFormatKey,
                    ContentHash = p.ContentHash,
                    LifecycleState = p.LifecycleState,
                    ModifiedByPrincipalId = p.LastModifiedByPrincipalId,
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }
    }
}
