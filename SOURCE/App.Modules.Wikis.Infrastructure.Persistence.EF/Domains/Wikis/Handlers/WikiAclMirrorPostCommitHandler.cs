using App.Modules.Sys.Infrastructure.Domains.Principals.Services;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Handlers
{
    /// <summary>
    /// Rewrites a system wiki's <c>wiki.yaml</c> when one of its access grants changes.
    /// </summary>
    /// <remarks>
    /// Objective: the grants are part of the mirrored wiki, so a restore does not bring back an open or locked
    /// wiki (ADR-044 decision 5, D13). Constellation: see <see cref="WikiMirrorPostCommitHandlerBase{TEntity}"/>.
    /// A wiki-wide or namespace grant names its wiki directly; a page-scoped grant is resolved to its wiki by the
    /// writer. Invariant: the writer ignores a wiki that is not system content, so this handler can react to every
    /// grant without knowing.
    /// </remarks>
    public sealed class WikiAclMirrorPostCommitHandler : WikiMirrorPostCommitHandlerBase<WikiAcl>
    {
        /// <summary>Initialises a new instance of the handler.</summary>
        /// <param name="dateTimeService">The shared clock.</param>
        /// <param name="principalService">The principal service.</param>
        /// <param name="scopeFactory">Creates the scope the sync runs in.</param>
        /// <param name="logger">The logger.</param>
        public WikiAclMirrorPostCommitHandler(
            IUniversalDateTimeService dateTimeService,
            IPrincipalService principalService,
            IServiceScopeFactory scopeFactory,
            IAppLogger logger)
            : base(dateTimeService, principalService, scopeFactory, logger, EntityState.Added, EntityState.Modified, EntityState.Deleted)
        {
        }

        /// <inheritdoc />
        protected override Guid? SelectId(WikiAcl entity)
        {
            return entity.WikiFK ?? entity.WikiPageFK;
        }

        /// <inheritdoc />
        protected override Task SyncAsync(IWikiMirrorWriter writer, Guid id, CancellationToken cancellationToken)
        {
            return writer.SyncWikiAsync(id, cancellationToken);
        }
    }
}
