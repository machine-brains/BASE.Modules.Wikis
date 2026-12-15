using App.Modules.Sys.Infrastructure.Domains.Principals.Services;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Handlers
{
    /// <summary>
    /// Writes the file of a system wiki WikiPageDraft after its save commits.
    /// </summary>
    /// <remarks>
    /// Objective: the second place of the two-place save for this record. Constellation: see
    /// <see cref="WikiMirrorPostCommitHandlerBase{TEntity}"/>. Invariant: a draft change is synced through its page, so one method writes the live file, the draft file and removes a closed draft's file.
    /// </remarks>
    public sealed class WikiPageDraftMirrorPostCommitHandler : WikiMirrorPostCommitHandlerBase<WikiPageDraft>
    {
        /// <summary>Initialises a new instance of the handler.</summary>
        /// <param name="dateTimeService">The shared clock.</param>
        /// <param name="principalService">The principal service.</param>
        /// <param name="scopeFactory">Creates the scope the sync runs in.</param>
        /// <param name="logger">The logger.</param>
        public WikiPageDraftMirrorPostCommitHandler(
            IUniversalDateTimeService dateTimeService,
            IPrincipalService principalService,
            IServiceScopeFactory scopeFactory,
            IAppLogger logger)
            : base(dateTimeService, principalService, scopeFactory, logger, EntityState.Added, EntityState.Modified)
        {
        }

        /// <inheritdoc />
        protected override Guid? SelectId(WikiPageDraft entity)
        {
            return entity.MirrorState == WikiMirrorState.Pending ? entity.WikiPageFK : null;
        }

        /// <inheritdoc />
        protected override Task SyncAsync(IWikiMirrorWriter writer, Guid id, CancellationToken cancellationToken)
        {
            return writer.SyncPageAsync(id, cancellationToken);
        }
    }
}
