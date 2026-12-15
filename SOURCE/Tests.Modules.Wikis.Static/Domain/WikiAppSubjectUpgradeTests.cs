using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Infrastructure.Domains.Wikis.DbSeeders;
using App.Modules.Wikis.Infrastructure.Persistence.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Tests.Modules.Wikis.Static.Domain
{
    /// <summary>
    /// Proves the one-time upgrade of wikis that existed before ADR-044 (the migration leaves them with no subject).
    /// </summary>
    /// <remarks>
    /// Objective: a platform wiki saved by an older build becomes an App, system-content wiki, while an operator's
    /// own wiki and an already upgraded wiki are left exactly as they are, and a second run changes nothing.
    /// </remarks>
    public sealed class WikiAppSubjectUpgradeTests
    {
        private static ModuleDbContext NewDb()
        {
            return new TestUpgradeDbContext(new DbContextOptionsBuilder<ModuleDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        }

        private static Wiki OldWiki(string key, Guid id)
        {
            return new Wiki { Id = id, Key = key, Title = key, SubjectKind = 0, SubjectId = Guid.Empty, CultureCode = string.Empty, IsSystemContent = false, Enabled = true };
        }

        private static void Run(ModuleDbContext db)
        {
            ServiceCollection services = new ServiceCollection();
            services.AddSingleton(db);
            services.AddSingleton(Substitute.For<IAppLogger>());
            new WikiAppSubjectUpgradeDbSeederInitialiser().Initialise(services.BuildServiceProvider());
        }

        [Fact]
        public void An_old_platform_wiki_becomes_an_app_system_wiki_and_a_second_run_changes_nothing()
        {
            ModuleDbContext db = NewDb();
            Guid id = WikiSubjects.AppWikiId("commons", WikiDomainConstants.NeutralCultureCode);
            db.Wikis.Add(OldWiki("commons", id));
            db.SaveChanges();

            Run(db);
            Run(db);

            Wiki upgraded = db.Wikis.Single(wiki => wiki.Id == id);
            Assert.Equal(WikiSubjectKind.App, upgraded.SubjectKind);
            Assert.Equal(WikiSubjects.AppSubjectId, upgraded.SubjectId);
            Assert.Equal(WikiDomainConstants.NeutralCultureCode, upgraded.CultureCode);
            Assert.True(upgraded.IsSystemContent);
        }

        [Fact]
        public void An_operators_wiki_and_a_wiki_with_another_id_are_left_alone()
        {
            ModuleDbContext db = NewDb();
            Guid ownId = Guid.NewGuid();
            Guid strayId = Guid.NewGuid();
            db.Wikis.Add(OldWiki("my-own-notes", ownId));
            db.Wikis.Add(OldWiki("intranet", strayId));
            db.SaveChanges();

            Run(db);

            Assert.All(db.Wikis.ToList(), wiki =>
            {
                Assert.Equal((WikiSubjectKind)0, wiki.SubjectKind);
                Assert.False(wiki.IsSystemContent);
            });
        }

        private sealed class TestUpgradeDbContext : ModuleDbContext
        {
            public TestUpgradeDbContext(DbContextOptions<ModuleDbContext> options)
                : base(options)
            {
            }

            /// <summary>Fills the row-version column SQL Server would generate; the in-memory provider requires it.</summary>
            public override int SaveChanges(bool acceptAllChangesOnSuccess)
            {
                foreach (Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry in this.ChangeTracker.Entries().Where(e => e.State == EntityState.Added))
                {
                    if (entry.Metadata.FindProperty("Timestamp") is not null && entry.Property("Timestamp").CurrentValue is null)
                    {
                        entry.Property("Timestamp").CurrentValue = new byte[8];
                    }
                }

                return base.SaveChanges(acceptAllChangesOnSuccess);
            }
        }
    }
}
