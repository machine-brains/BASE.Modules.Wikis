using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Initialisation.Services.Seeding;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Infrastructure.Persistence.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.DbSeeders
{
    /// <summary>
    /// Once, on a database that held wikis before ADR-044, turns the platform's own wiki rows into App-subject,
    /// system-content wikis.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the migration adds the subject, culture and system-content columns with neutral defaults, so a wiki
    /// created earlier (<c>commons</c>, <c>developers</c>, <c>intranet</c>, <c>repo1</c>, <c>resources</c>,
    /// <c>settings</c>) would stay "no subject, no language, not system content": it would not be mirrored, and the
    /// access rules would not treat it as an App wiki. The seed reconciler cannot fix it because it only adds
    /// missing rows by id, and these rows already have the seeded id.
    /// </para>
    /// <para>
    /// Constellation: runs before the seed reconciler (<see cref="Order"/> 140). It only touches a row whose key is a
    /// platform wiki key, whose id is the seeded id and whose subject kind is still the unset default, so an
    /// operator's wiki of another key, or a wiki already upgraded, is never changed. Invariant: running it twice
    /// changes nothing; a failure is logged and does not stop the host.
    /// </para>
    /// </remarks>
    public sealed class WikiAppSubjectUpgradeDbSeederInitialiser : IModuleDbSeederInitialiser
    {
        /// <inheritdoc />
        public string InitialiserName => "WikisAppSubjectUpgrade";

        /// <inheritdoc />
        public int Order => 140;

        /// <inheritdoc />
        public void Initialise(IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(serviceProvider);

            using IServiceScope scope = serviceProvider.CreateScope();
            IAppLogger logger = scope.ServiceProvider.GetRequiredService<IAppLogger>();
            try
            {
                ModuleDbContext db = scope.ServiceProvider.GetRequiredService<ModuleDbContext>();
                List<Wiki> unset = db.Wikis
                    .IgnoreQueryFilters()
                    .Where(wiki => (int)wiki.SubjectKind == 0 && WikiRootKeys.All.Contains(wiki.Key))
                    .ToList();

                int upgraded = 0;
                foreach (Wiki wiki in unset)
                {
                    if (wiki.Id != WikiSubjects.AppWikiId(wiki.Key, WikiDomainConstants.NeutralCultureCode))
                    {
                        continue;
                    }

                    wiki.SubjectKind = WikiSubjectKind.App;
                    wiki.SubjectId = WikiSubjects.AppSubjectId;
                    wiki.CultureCode = WikiDomainConstants.NeutralCultureCode;
                    wiki.IsSystemContent = true;
                    upgraded++;
                }

                if (upgraded > 0)
                {
                    db.SaveChanges();
                    logger.LogInformation("Wiki upgrade: {0} platform wikis moved to the App subject.", upgraded);
                }
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Wiki App-subject upgrade failed at startup; the wikis keep their earlier values.");
            }
        }
    }
}
