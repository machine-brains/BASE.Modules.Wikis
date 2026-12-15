using App.Modules.Sys.Infrastructure.Domains.Persistence.Relational.EF.Interceptors.Implementations.Base;
using App.Modules.Sys.Infrastructure.Domains.Principals.Services;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Handlers
{
    /// <summary>
    /// Base of the post-commit handlers that write a system wiki's files after a save commits.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the file is written after the database transaction commits, never before, so a rolled-back save
    /// cannot leave a file behind (database first, files second). Pattern: <c>ViewDefinitionVersionAssetMirrorPostCommitHandler</c>.
    /// </para>
    /// <para>
    /// Constellation: a concrete handler names the entity, the states to react to and how to run the sync for it.
    /// The work runs in a fresh scope with its own database context, so it does not re-enter the committing context,
    /// and inside <see cref="WikiMirrorScope"/>-aware code the writer's own state save is not mirrored again.
    /// Invariants: a failure is logged and never thrown into the save; nothing is written for a record that is not
    /// marked for mirroring.
    /// </para>
    /// </remarks>
    /// <typeparam name="TEntity">The entity this handler watches.</typeparam>
    public abstract class WikiMirrorPostCommitHandlerBase<TEntity> : DbContextPostCommitProcessingStrategyBase<TEntity>
        where TEntity : class
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IAppLogger _logger;

        /// <summary>Initialises a new instance of the handler.</summary>
        /// <param name="dateTimeService">The shared clock.</param>
        /// <param name="principalService">The principal service.</param>
        /// <param name="scopeFactory">Creates the scope the sync runs in.</param>
        /// <param name="logger">The logger.</param>
        /// <param name="states">The entity states to react to.</param>
        protected WikiMirrorPostCommitHandlerBase(
            IUniversalDateTimeService dateTimeService,
            IPrincipalService principalService,
            IServiceScopeFactory scopeFactory,
            IAppLogger logger,
            params EntityState[] states)
            : base(dateTimeService, principalService, states)
        {
            this._scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>Gets the id to sync for a captured entity, or null when this save needs no file work.</summary>
        /// <param name="entity">The captured entity.</param>
        protected abstract Guid? SelectId(TEntity entity);

        /// <summary>Runs the sync for the selected id.</summary>
        /// <param name="writer">The mirror writer.</param>
        /// <param name="id">The selected id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        protected abstract Task SyncAsync(IWikiMirrorWriter writer, Guid id, CancellationToken cancellationToken);

        /// <inheritdoc />
        protected override void OnCapture(TEntity entity, EntityEntry entry, DbContext dbContext)
        {
            ArgumentNullException.ThrowIfNull(entity);

            if (WikiMirrorScope.IsWriting)
            {
                return;
            }

            Guid? id = this.SelectId(entity);
            if (id is null || id == Guid.Empty)
            {
                return;
            }

            Guid target = id.Value;
            this.SchedulePostCommit(dbContext, _ => this.Run(target));
        }

        private void Run(Guid id)
        {
            try
            {
                using IServiceScope scope = this._scopeFactory.CreateScope();
                IWikiMirrorWriter writer = scope.ServiceProvider.GetRequiredService<IWikiMirrorWriter>();
                this.SyncAsync(writer, id, CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                // The database already committed; a file failure must never fail the save. The record stays Pending
                // for the sweep to repair.
                this._logger.LogError(exception, "Wiki mirror sync failed for record {0}; it stays pending for the sweep.", id);
            }
        }
    }
}
