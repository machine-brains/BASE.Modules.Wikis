using System.Security.Cryptography;
using System.Text;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.ObjectStorage.Services;
using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror;
using App.Modules.Wikis.Infrastructure.Persistence.EF;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Tests.Modules.Wikis.Static.Helpers;

namespace Tests.Modules.Wikis.Static.Domain
{
    /// <summary>
    /// Gate tests for the two-place save of system wikis (ADR-044): the file shape, the writer and its verification, the
    /// sweep, and a wipe-and-restore that must give back identical wikis, pages, drafts and grants.
    /// </summary>
    /// <remarks>
    /// Objective: prove the guarantees of plan section 2.5 without a disk or a SQL Server: atomic-by-contract writes
    /// are exercised through an in-memory file fake, and the database is an in-memory EF database. Invariant: only
    /// system wikis are mirrored; the database wins on restore; a changed file is reported, not overwritten.
    /// </remarks>
    [Trait(TestTraits.Mode, TestTraits.Modes.Static)]
    [Trait(TestTraits.Capability, TestTraits.Capabilities.Pages)]
    [Trait(TestTraits.Quality, TestTraits.Iso25010.Reliability.Recoverability)]
    public class WikiMirrorTests
    {
        private sealed class InMemoryFiles : IWikiContentFiles
        {
            public Dictionary<string, string> Text { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public Dictionary<string, byte[]> Bytes { get; } = new Dictionary<string, byte[]>(StringComparer.Ordinal);

            public bool IsAvailable { get; set; } = true;

            private static string Sha(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

            public Task<WikiFileWriteResult> WriteTextAsync(string relativePath, string content, CancellationToken cancellationToken = default)
            {
                this.Text[relativePath] = content;
                return Task.FromResult(new WikiFileWriteResult(true, Sha(Encoding.UTF8.GetBytes(content)), null));
            }

            public Task<WikiFileWriteResult> WriteBytesAsync(string relativePath, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
            {
                this.Bytes[relativePath] = content.ToArray();
                return Task.FromResult(new WikiFileWriteResult(true, Sha(content.ToArray()), null));
            }

            public Task<bool> DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(this.Text.Remove(relativePath) | this.Bytes.Remove(relativePath));
            }

            public Task<WikiFileReadResult> ReadTextAsync(string relativePath, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(this.Text.TryGetValue(relativePath, out string? text)
                    ? new WikiFileReadResult(true, text, Sha(Encoding.UTF8.GetBytes(text)), null)
                    : new WikiFileReadResult(false, null, null, null));
            }

            public Task<IReadOnlyList<string>> ListAsync(string relativeRoot, CancellationToken cancellationToken = default)
            {
                IReadOnlyList<string> all = this.Text.Keys.Concat(this.Bytes.Keys)
                    .Where(k => k.StartsWith(relativeRoot + "/", StringComparison.Ordinal))
                    .OrderBy(k => k, StringComparer.Ordinal)
                    .ToList();
                return Task.FromResult(all);
            }
        }

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        /// <summary>
        /// The real module context over an in-memory database; it fills the row-version column that SQL Server would
        /// generate, because the in-memory provider treats it as a required value.
        /// </summary>
        private sealed class TestWikisDbContext : ModuleDbContext
        {
            public TestWikisDbContext(DbContextOptions<ModuleDbContext> options)
                : base(options)
            {
            }

            public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
            {
                foreach (Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry in this.ChangeTracker.Entries().Where(e => e.State == EntityState.Added))
                {
                    if (entry.Metadata.FindProperty("Timestamp") is not null && entry.Property("Timestamp").CurrentValue is null)
                    {
                        entry.Property("Timestamp").CurrentValue = new byte[8];
                    }
                }

                return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            }
        }

        private static ModuleDbContext NewDb(string name)
        {
            return new TestWikisDbContext(new DbContextOptionsBuilder<ModuleDbContext>().UseInMemoryDatabase(name).Options);
        }

        private static WikiConfigurationsGroup Config(bool mirror = true, bool recovery = true)
        {
            return new WikiConfigurationsGroup { MirrorEnabled = mirror, RecoveryImportEnabled = recovery };
        }

        private static WikiMirrorWriter Writer(ModuleDbContext db, InMemoryFiles files, WikiConfigurationsGroup config)
        {
            return new WikiMirrorWriter(db, files, config, Substitute.For<IObjectStorageService>(), Substitute.For<IAppLogger>());
        }

        private static async Task<(Wiki Wiki, WikiPage Page)> SeedAsync(ModuleDbContext db, bool system = true, string body = "# Home\n\nHello **world**.")
        {
            Wiki wiki = new Wiki
            {
                Id = WikiSubjects.AppWikiId("help", "und"),
                SubjectKind = WikiSubjectKind.App,
                SubjectId = WikiSubjects.AppSubjectId,
                CultureCode = "und",
                Key = "help",
                Title = "Help",
                Enabled = true,
                ReleaseMode = WikiReleaseMode.Draft,
                IsSystemContent = system,
            };
            WikiPage page = new WikiPage
            {
                Id = Guid.NewGuid(),
                WikiFK = wiki.Id,
                Path = "integrations/authentication",
                Slug = "authentication",
                Title = "Authentication",
                Enabled = true,
                Body = body,
                ContentFormatKey = "markdown",
                ContentHash = WikiContentHasher.ComputeHash(body),
                LifecycleState = RecordLifecycleState.Released,
                ReleasedOnUtc = new DateTime(2026, 12, 14, 1, 2, 3, DateTimeKind.Utc),
                MirrorState = system ? WikiMirrorState.Pending : WikiMirrorState.NotMirrored,
            };
            db.Wikis.Add(wiki);
            db.WikiPages.Add(page);
            db.WikiAcls.Add(new WikiAcl { Id = Guid.NewGuid(), WikiFK = wiki.Id, PrincipalId = Guid.Empty, PrincipalType = 4, PermissionKey = "permission!wikis/Wikis/Read" });
            db.WikiAcls.Add(new WikiAcl { Id = Guid.NewGuid(), WikiFK = wiki.Id, PathPrefix = "integrations", PrincipalId = Guid.NewGuid(), PrincipalType = 2, PermissionKey = "permission!wikis/Wikis/Author" });
            await db.SaveChangesAsync(Ct);
            return (wiki, page);
        }

        public static IEnumerable<object[]> AwkwardBodies()
        {
            yield return new object[] { "plain" };
            yield return new object[] { "# Title\n\nParagraph with 'quotes' and \"double\" and: colons." };
            yield return new object[] { "  leading spaces\n\ttab line\ntrailing spaces   \n" };
            yield return new object[] { "ends with newline\n" };
            yield return new object[] { "\n\nstarts with blank lines" };
            yield return new object[] { "line one\n\n\nline four" };
            yield return new object[] { "---\nfront: matter\n---\nbody" };
            yield return new object[] { "#wiki:id=00000000-0000-0000-0000-000000000001\nlooks like a header" };
            yield return new object[] { "a | b\n- list\n* star\n> quote\n`code`" };
            yield return new object[] { "unicode: māori kōrero é 中文 \U0001F600" };
            yield return new object[] { "very long " + new string('x', 5000) };
            yield return new object[] { "control\u0001char" };
            yield return new object[] { "separator\u2028here" };
            yield return new object[] { "key: value\nother: |\n  nested" };
        }

        [Theory]
        [MemberData(nameof(AwkwardBodies))]
        public void WhenAPageIsWrittenAndReadBack_ThenTheTextIsIdenticalByteForByte(string body)
        {
            string normalised = WikiContentHasher.Normalise(body);
            WikiMirrorPageDocument document = new WikiMirrorPageDocument
            {
                Id = Guid.NewGuid(),
                WikiId = Guid.NewGuid(),
                Path = "a/b c/d",
                State = "Released",
                ReleasedOnUtc = new DateTime(2026, 12, 14, 1, 2, 3, DateTimeKind.Utc),
                Format = "markdown",
                Title = "It's a \"title\": with colon",
                Description = "line\nbreak",
                Body = normalised,
            };

            string text = WikiMirrorCodec.WritePage(document);

            Assert.True(WikiMirrorCodec.TryParsePage(text, out WikiMirrorPageDocument back, out string error), error);
            Assert.Equal(normalised, back.Body);
            Assert.Equal(document.Title, back.Title);
            Assert.Equal(document.Description, back.Description);
            Assert.Equal(document.Id, back.Id);
            Assert.Equal(document.Path, back.Path);
            Assert.Equal(document.ReleasedOnUtc, back.ReleasedOnUtc);
        }

        [Fact]
        public void WhenAWikiIsWrittenAndReadBack_ThenItsGrantsAndNamespaceScopesSurvive()
        {
            WikiMirrorWikiDocument document = new WikiMirrorWikiDocument
            {
                Id = Guid.NewGuid(), SubjectKind = "Module", SubjectId = Guid.NewGuid(), Key = "continuum", CultureCode = "mi",
                Title = "Continuum", Description = "d", Enabled = true, ReleaseMode = "Draft", RequiresReview = true,
                Grants = new List<WikiMirrorGrant>
                {
                    new WikiMirrorGrant { Id = Guid.NewGuid(), PermissionKey = "permission!wikis/Wikis/Read", PrincipalType = 4, PrincipalId = Guid.Empty },
                    new WikiMirrorGrant { Id = Guid.NewGuid(), PermissionKey = "permission!wikis/Wikis/Author", PrincipalType = 2, PrincipalId = Guid.NewGuid(), PathPrefix = "finance" },
                    new WikiMirrorGrant { Id = Guid.NewGuid(), PermissionKey = "permission!wikis/Wikis/Release", PrincipalType = 1, PrincipalId = Guid.NewGuid(), PageId = Guid.NewGuid() },
                },
            };

            Assert.True(WikiMirrorCodec.TryParseWiki(WikiMirrorCodec.WriteWiki(document), out WikiMirrorWikiDocument back, out string error), error);
            Assert.Equal(document.Id, back.Id);
            Assert.Equal("Module", back.SubjectKind);
            Assert.True(back.RequiresReview);
            Assert.Equal(3, back.Grants.Count);
            Assert.Contains(back.Grants, g => g.PathPrefix == "finance");
            Assert.Contains(back.Grants, g => g.PageId.HasValue);
            Assert.Contains(back.Grants, g => g.PathPrefix is null && !g.PageId.HasValue);
        }

        [Fact]
        public void WhenAFileIsNotWhatItClaims_ThenItDoesNotParse()
        {
            Assert.False(WikiMirrorCodec.TryParsePage("title: x\nbody: y\n", out _, out _));
            Assert.False(WikiMirrorCodec.TryParsePage("#wiki:id=not-a-guid\n#wiki:wiki=also-not\n", out _, out _));
        }

        [Fact]
        public void WhenTheLongestPossiblePathIsBuilt_ThenItStaysWithinTheWindowsBudget()
        {
            int longestWithBaseCheckout = WikiMirrorLayout.LongestPathLength(58, WikiDomainConstants.DefaultMirrorModuleRoot);
            Assert.True(longestWithBaseCheckout <= 240, "The longest mirror path is " + longestWithBaseCheckout + " characters.");
        }

        [Fact]
        public void WhenALayoutIsBuilt_ThenTheRecordFolderIsTheIdentityAndNeutralLanguageIsLeftOff()
        {
            Guid subject = Guid.NewGuid();
            Guid page = Guid.NewGuid();
            string folder = WikiMirrorLayout.WikiFolder("Wiki", subject, "help", "und");
            Assert.Equal("Wiki/" + subject.ToString("D") + "/help", folder);
            Assert.Equal(folder + "/" + page.ToString("D") + "/current.yaml", WikiMirrorLayout.CurrentFile(folder, page));
            Assert.Equal(folder + "/" + page.ToString("D") + "/draft.yaml", WikiMirrorLayout.DraftFile(folder, page));
            Assert.EndsWith("/help.mi", WikiMirrorLayout.WikiFolder("Wiki", subject, "help", "mi"), StringComparison.Ordinal);
            Assert.Null(WikiMirrorLayout.RootFor(WikiSubjectKind.Principal, Config()));
            Assert.Null(WikiMirrorLayout.RootFor(WikiSubjectKind.Project, Config()));
        }

        [Fact]
        public async Task WhenASystemPageIsSynced_ThenItsFileIsWrittenVerifiedAndMarkedInSync()
        {
            using ModuleDbContext db = NewDb(nameof(WhenASystemPageIsSynced_ThenItsFileIsWrittenVerifiedAndMarkedInSync));
            InMemoryFiles files = new InMemoryFiles();
            (Wiki wiki, WikiPage page) = await SeedAsync(db);

            await Writer(db, files, Config()).SyncPageAsync(page.Id, Ct);

            string path = WikiMirrorLayout.CurrentFile(WikiMirrorLayout.WikiFolder("Wiki", wiki.SubjectId, "help", "und"), page.Id);
            Assert.True(files.Text.ContainsKey(path));
            Assert.Contains("#wiki:path=integrations/authentication", files.Text[path], StringComparison.Ordinal);
            Assert.Equal(WikiMirrorState.InSync, (await db.WikiPages.AsNoTracking().FirstAsync(p => p.Id == page.Id, Ct)).MirrorState);
        }

        [Fact]
        public async Task WhenTheWikiIsNotSystemContent_ThenNothingIsEverWritten()
        {
            using ModuleDbContext db = NewDb(nameof(WhenTheWikiIsNotSystemContent_ThenNothingIsEverWritten));
            InMemoryFiles files = new InMemoryFiles();
            (_, WikiPage page) = await SeedAsync(db, system: false);

            await Writer(db, files, Config()).SyncPageAsync(page.Id, Ct);

            Assert.Empty(files.Text);
        }

        [Fact]
        public async Task WhenMirroringIsOffOrTheRootIsMissing_ThenNothingIsWrittenAndTheRecordStaysPending()
        {
            using ModuleDbContext db = NewDb(nameof(WhenMirroringIsOffOrTheRootIsMissing_ThenNothingIsWrittenAndTheRecordStaysPending));
            InMemoryFiles files = new InMemoryFiles();
            (_, WikiPage page) = await SeedAsync(db);

            await Writer(db, files, Config(mirror: false)).SyncPageAsync(page.Id, Ct);
            files.IsAvailable = false;
            await Writer(db, files, Config()).SyncPageAsync(page.Id, Ct);

            Assert.Empty(files.Text);
            Assert.Equal(WikiMirrorState.Pending, (await db.WikiPages.AsNoTracking().FirstAsync(p => p.Id == page.Id, Ct)).MirrorState);
        }

        [Fact]
        public async Task WhenADraftIsOpen_ThenItsFileIsWritten_AndWhenItIsClosed_ThenTheFileIsRemoved()
        {
            using ModuleDbContext db = NewDb(nameof(WhenADraftIsOpen_ThenItsFileIsWritten_AndWhenItIsClosed_ThenTheFileIsRemoved));
            InMemoryFiles files = new InMemoryFiles();
            (Wiki wiki, WikiPage page) = await SeedAsync(db);
            WikiPageDraft draft = new WikiPageDraft
            {
                Id = Guid.NewGuid(), WikiPageFK = page.Id, IsOpen = true, Title = "Draft", Body = "work in progress", ContentFormatKey = "markdown",
                ContentHash = WikiContentHasher.ComputeHash("work in progress"), BasedOnContentHash = page.ContentHash, MirrorState = WikiMirrorState.Pending,
            };
            db.WikiPageDrafts.Add(draft);
            await db.SaveChangesAsync(Ct);
            string draftPath = WikiMirrorLayout.DraftFile(WikiMirrorLayout.WikiFolder("Wiki", wiki.SubjectId, "help", "und"), page.Id);

            WikiMirrorWriter writer = Writer(db, files, Config());
            await writer.SyncPageAsync(page.Id, Ct);
            Assert.True(files.Text.ContainsKey(draftPath));
            Assert.Contains("#wiki:based-on=" + page.ContentHash, files.Text[draftPath], StringComparison.Ordinal);

            WikiPageDraft tracked = await db.WikiPageDrafts.FirstAsync(d => d.Id == draft.Id, Ct);
            tracked.IsOpen = false;
            await db.SaveChangesAsync(Ct);
            await writer.SyncPageAsync(page.Id, Ct);

            Assert.False(files.Text.ContainsKey(draftPath));
        }

        [Fact]
        public async Task WhenAFileWasChangedOutsideTheApp_ThenTheSweepReportsAConflictAndDoesNotOverwriteIt()
        {
            using ModuleDbContext db = NewDb(nameof(WhenAFileWasChangedOutsideTheApp_ThenTheSweepReportsAConflictAndDoesNotOverwriteIt));
            InMemoryFiles files = new InMemoryFiles();
            (Wiki wiki, WikiPage page) = await SeedAsync(db);
            WikiMirrorWriter writer = Writer(db, files, Config());
            await writer.SyncPageAsync(page.Id, Ct);
            string path = WikiMirrorLayout.CurrentFile(WikiMirrorLayout.WikiFolder("Wiki", wiki.SubjectId, "help", "und"), page.Id);
            string edited = files.Text[path].Replace("Hello", "Edited by hand", StringComparison.Ordinal);
            files.Text[path] = edited;

            WikiMirrorSweepReport report = await writer.SweepAsync(Ct);

            Assert.Equal(1, report.Conflicts);
            Assert.Contains(report.Diagnostics, d => d.Code == "WIKI_MIRROR_CONFLICT");
            Assert.Equal(edited, files.Text[path]);
            Assert.Equal(WikiMirrorState.Conflict, (await db.WikiPages.AsNoTracking().FirstAsync(p => p.Id == page.Id, Ct)).MirrorState);
        }

        [Fact]
        public async Task WhenAFileIsMissingAndTheRowIsPending_ThenTheSweepRepairsItFromTheDatabase()
        {
            using ModuleDbContext db = NewDb(nameof(WhenAFileIsMissingAndTheRowIsPending_ThenTheSweepRepairsItFromTheDatabase));
            InMemoryFiles files = new InMemoryFiles();
            (_, WikiPage page) = await SeedAsync(db);

            WikiMirrorSweepReport report = await Writer(db, files, Config()).SweepAsync(Ct);

            Assert.Equal(1, report.Repaired);
            Assert.Contains(files.Text.Keys, k => k.EndsWith("/" + page.Id.ToString("D") + "/current.yaml", StringComparison.Ordinal));
            Assert.Contains(files.Text.Keys, k => k.EndsWith("/wiki.yaml", StringComparison.Ordinal));
        }

        [Fact]
        public async Task WhenTheDatabaseIsWiped_ThenRestoreGivesBackTheSameWikiPagesDraftAndGrants()
        {
            InMemoryFiles files = new InMemoryFiles();
            Guid pageId;
            Guid wikiId;
            using (ModuleDbContext before = NewDb(nameof(WhenTheDatabaseIsWiped_ThenRestoreGivesBackTheSameWikiPagesDraftAndGrants) + "-before"))
            {
                (Wiki wiki, WikiPage page) = await SeedAsync(before, body: "  # Indented\nand a trailing line\n");
                pageId = page.Id;
                wikiId = wiki.Id;
                before.WikiPageDrafts.Add(new WikiPageDraft
                {
                    Id = Guid.NewGuid(), WikiPageFK = page.Id, IsOpen = true, Title = "Draft title", Body = "draft body", ContentFormatKey = "markdown",
                    ContentHash = WikiContentHasher.ComputeHash("draft body"), BasedOnContentHash = page.ContentHash, MirrorState = WikiMirrorState.Pending,
                });
                await before.SaveChangesAsync(Ct);
                await Writer(before, files, Config()).SweepAsync(Ct);
            }

            using ModuleDbContext after = NewDb(nameof(WhenTheDatabaseIsWiped_ThenRestoreGivesBackTheSameWikiPagesDraftAndGrants) + "-after");
            WikiMirrorRecoveryReport report = await new WikiMirrorRecoveryService(after, files, Config()).ImportMissingAsync(Ct);

            Assert.Equal(1, report.WikisImported);
            Assert.Equal(1, report.PagesImported);
            Assert.Equal(1, report.DraftsImported);
            Assert.Equal(0, report.Quarantined);
            Wiki restored = await after.Wikis.AsNoTracking().SingleAsync(Ct);
            Assert.Equal(wikiId, restored.Id);
            Assert.True(restored.IsSystemContent);
            Assert.Equal(WikiReleaseMode.Draft, restored.ReleaseMode);
            WikiPage restoredPage = await after.WikiPages.AsNoTracking().SingleAsync(Ct);
            Assert.Equal(pageId, restoredPage.Id);
            Assert.Equal("integrations/authentication", restoredPage.Path);
            Assert.Equal("  # Indented\nand a trailing line\n", restoredPage.Body);
            Assert.Equal(RecordLifecycleState.Released, restoredPage.LifecycleState);
            WikiPageDraft restoredDraft = await after.WikiPageDrafts.AsNoTracking().SingleAsync(Ct);
            Assert.True(restoredDraft.IsOpen);
            Assert.Equal("draft body", restoredDraft.Body);
            List<WikiAcl> grants = await after.WikiAcls.AsNoTracking().ToListAsync(Ct);
            Assert.Equal(2, grants.Count);
            Assert.Contains(grants, g => g.PathPrefix == "integrations");
        }

        [Fact]
        public async Task WhenASeederAlreadyCreatedTheWikiRow_ThenRestoreStillImportsItsPages()
        {
            InMemoryFiles files = new InMemoryFiles();
            using (ModuleDbContext before = NewDb(nameof(WhenASeederAlreadyCreatedTheWikiRow_ThenRestoreStillImportsItsPages) + "-before"))
            {
                await SeedAsync(before);
                await Writer(before, files, Config()).SweepAsync(Ct);
            }

            using ModuleDbContext after = NewDb(nameof(WhenASeederAlreadyCreatedTheWikiRow_ThenRestoreStillImportsItsPages) + "-after");
            after.Wikis.Add(new Wiki
            {
                Id = WikiSubjects.AppWikiId("help", "und"), SubjectKind = WikiSubjectKind.App, SubjectId = WikiSubjects.AppSubjectId,
                CultureCode = "und", Key = "help", Title = "Help", Enabled = true, IsSystemContent = true,
            });
            await after.SaveChangesAsync(Ct);

            WikiMirrorRecoveryReport report = await new WikiMirrorRecoveryService(after, files, Config()).ImportMissingAsync(Ct);

            Assert.Equal(0, report.WikisImported);
            Assert.Equal(1, report.PagesImported);
            Assert.Equal(0, report.Quarantined);
        }

        [Fact]
        public async Task WhenAPageFileDoesNotMatchItsFolder_ThenItIsQuarantinedAndNeverAdopted()
        {
            InMemoryFiles files = new InMemoryFiles();
            Wiki wiki;
            WikiPage page;
            using (ModuleDbContext before = NewDb(nameof(WhenAPageFileDoesNotMatchItsFolder_ThenItIsQuarantinedAndNeverAdopted) + "-before"))
            {
                (wiki, page) = await SeedAsync(before);
                await Writer(before, files, Config()).SweepAsync(Ct);
            }

            string folder = WikiMirrorLayout.WikiFolder("Wiki", wiki.SubjectId, "help", "und");
            string good = WikiMirrorLayout.CurrentFile(folder, page.Id);
            string wrongFolder = WikiMirrorLayout.CurrentFile(folder, Guid.NewGuid());
            files.Text[wrongFolder] = files.Text[good];
            files.Text.Remove(good);

            using ModuleDbContext after = NewDb(nameof(WhenAPageFileDoesNotMatchItsFolder_ThenItIsQuarantinedAndNeverAdopted) + "-after");
            WikiMirrorRecoveryReport report = await new WikiMirrorRecoveryService(after, files, Config()).ImportMissingAsync(Ct);

            Assert.Equal(0, report.PagesImported);
            Assert.Equal(1, report.Quarantined);
            Assert.Contains(report.Diagnostics, d => d.Code == "WIKI_RECOVERY_INVALID");
            Assert.False(files.Text.ContainsKey(wrongFolder));
            Assert.Contains(files.Text.Keys, k => k.Contains("/_quarantine/", StringComparison.Ordinal));
            Assert.Empty(await after.WikiPages.ToListAsync(Ct));
        }

        [Fact]
        public async Task WhenAnotherPageAlreadyHasThePath_ThenTheFileIsReportedAsAConflictAndLeftAlone()
        {
            InMemoryFiles files = new InMemoryFiles();
            Wiki wiki;
            WikiPage page;
            using (ModuleDbContext before = NewDb(nameof(WhenAnotherPageAlreadyHasThePath_ThenTheFileIsReportedAsAConflictAndLeftAlone) + "-before"))
            {
                (wiki, page) = await SeedAsync(before);
                await Writer(before, files, Config()).SweepAsync(Ct);
            }

            using ModuleDbContext after = NewDb(nameof(WhenAnotherPageAlreadyHasThePath_ThenTheFileIsReportedAsAConflictAndLeftAlone) + "-after");
            after.Wikis.Add(new Wiki { Id = wiki.Id, SubjectKind = WikiSubjectKind.App, SubjectId = wiki.SubjectId, CultureCode = "und", Key = "help", Title = "Help", Enabled = true, IsSystemContent = true });
            after.WikiPages.Add(new WikiPage { Id = Guid.NewGuid(), WikiFK = wiki.Id, Path = page.Path, Slug = "authentication", Title = "Other", Enabled = true, Body = "x", ContentFormatKey = "markdown", ContentHash = WikiContentHasher.ComputeHash("x"), LifecycleState = RecordLifecycleState.Released });
            await after.SaveChangesAsync(Ct);

            WikiMirrorRecoveryReport report = await new WikiMirrorRecoveryService(after, files, Config()).ImportMissingAsync(Ct);

            Assert.Equal(0, report.PagesImported);
            Assert.Contains(report.Diagnostics, d => d.Code == "WIKI_RECOVERY_CONFLICT");
            Assert.Equal(1, await after.WikiPages.CountAsync(Ct));
        }

        [Fact]
        public async Task WhenRecoveryIsSwitchedOff_ThenNothingIsImported()
        {
            InMemoryFiles files = new InMemoryFiles();
            using (ModuleDbContext before = NewDb(nameof(WhenRecoveryIsSwitchedOff_ThenNothingIsImported) + "-before"))
            {
                await SeedAsync(before);
                await Writer(before, files, Config()).SweepAsync(Ct);
            }

            using ModuleDbContext after = NewDb(nameof(WhenRecoveryIsSwitchedOff_ThenNothingIsImported) + "-after");
            WikiMirrorRecoveryReport report = await new WikiMirrorRecoveryService(after, files, Config(recovery: false)).ImportMissingAsync(Ct);

            Assert.False(report.Available);
            Assert.Empty(await after.Wikis.ToListAsync(Ct));
        }
    }
}
