using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Initialisation.Services.Seeding;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.DbSeeders
{
    /// <summary>
    /// At startup, after every seeder has run, restores missing system-wiki records from <c>BASE.Contents</c> and
    /// repairs files that are behind the database.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: make the two-place save recoverable without a manual step (ADR-044 decision 6). The order matters:
    /// it runs last (<see cref="Order"/> 900) so the seeded wikis already exist and the restore only fills in what
    /// is missing, never rejecting a valid file because a seeder got there first.
    /// </para>
    /// <para>
    /// Constellation: <see cref="IWikiMirrorRecovery"/> imports; <see cref="IWikiMirrorWriter"/> then sweeps. Both are
    /// off unless configured (<c>RecoveryImportEnabled</c>, <c>MirrorEnabled</c>). Invariant: a failure is logged
    /// loudly and does not stop the host, because the database is authoritative and this is the recovery path.
    /// </para>
    /// </remarks>
    public sealed class WikiMirrorRecoveryDbSeederInitialiser : IModuleDbSeederInitialiser
    {
        /// <inheritdoc />
        public string InitialiserName => "WikisMirrorRecovery";

        /// <inheritdoc />
        public int Order => 900;

        /// <inheritdoc />
        public void Initialise(IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(serviceProvider);

            using IServiceScope scope = serviceProvider.CreateScope();
            IAppLogger logger = scope.ServiceProvider.GetRequiredService<IAppLogger>();
            try
            {
                WikiMirrorRecoveryReport recovery = scope.ServiceProvider
                    .GetRequiredService<IWikiMirrorRecovery>()
                    .ImportMissingAsync()
                    .GetAwaiter()
                    .GetResult();

                if (recovery.Available)
                {
                    logger.LogInformation(
                        "Wiki recovery: {0} wikis, {1} pages, {2} drafts imported; {3} files quarantined; {4} findings.",
                        recovery.WikisImported,
                        recovery.PagesImported,
                        recovery.DraftsImported,
                        recovery.Quarantined,
                        recovery.Diagnostics.Count);
                }

                WikiMirrorSweepReport sweep = scope.ServiceProvider
                    .GetRequiredService<IWikiMirrorWriter>()
                    .SweepAsync()
                    .GetAwaiter()
                    .GetResult();

                if (sweep.Available)
                {
                    logger.LogInformation(
                        "Wiki mirror sweep: {0} checked, {1} in sync, {2} repaired, {3} conflicts, {4} pending.",
                        sweep.Checked,
                        sweep.InSync,
                        sweep.Repaired,
                        sweep.Conflicts,
                        sweep.Pending);
                }
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Wiki mirror recovery or sweep failed at startup; the database remains authoritative.");
            }
        }
    }
}
