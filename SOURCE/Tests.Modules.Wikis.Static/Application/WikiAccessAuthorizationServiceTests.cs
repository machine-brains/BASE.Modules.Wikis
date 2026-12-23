using App.Modules.Sys.Application.Domains.Users.Context.Services;
using App.Modules.Sys.Infrastructure.Domains.Configuration.Configuration;
using App.Modules.Sys.Infrastructure.Domains.Configuration.Configuration.Services;
using App.Modules.Sys.Shared.Domains.AccessControl.Constants;
using App.Modules.Sys.Shared.Domains.AccessControl.Models.Enums;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using NSubstitute;
using Tests.Modules.Wikis.Static.Helpers;

namespace Tests.Modules.Wikis.Static.Application
{
    /// <summary>
    /// Tests the wiki access resolver: closed by default, namespaces as logical folders, and most-specific-scope-wins.
    /// </summary>
    /// <remarks>
    /// Objective: prove ADR-044 decisions 8 and D13 without a database. A request is decided by the most specific
    /// scope that has any grant for the permission (page, then the longest matching namespace, then the wiki), and
    /// the caller must match a grant there. Invariant: no grant at any applicable scope means no access, and a
    /// platform administrator is never locked out.
    /// </remarks>
    [Trait(TestTraits.Mode, TestTraits.Modes.Static)]
    [Trait(TestTraits.Capability, TestTraits.Capabilities.Authorization)]
    [Trait(TestTraits.Quality, TestTraits.Iso25010.FunctionalSuitability.Correctness)]
    public class WikiAccessAuthorizationServiceTests
    {
        private static readonly string Author = WikiPermissionsGroup.Permissions.Author;

        private readonly Guid _wikiId = Guid.NewGuid();
        private readonly Guid _caller = Guid.NewGuid();
        private readonly Guid _someoneElse = Guid.NewGuid();

        private WikiPage Page(string path)
        {
            return new WikiPage { Id = Guid.NewGuid(), WikiFK = this._wikiId, Path = path, Slug = path, Title = path, Enabled = true };
        }

        private WikiAcl WikiGrant(Guid user, PrincipalType type = PrincipalType.Persona)
        {
            return new WikiAcl { Id = Guid.NewGuid(), WikiFK = this._wikiId, PrincipalId = user, PrincipalType = (int)type, PermissionKey = Author };
        }

        private WikiAcl NamespaceGrant(string prefix, Guid user)
        {
            return new WikiAcl { Id = Guid.NewGuid(), WikiFK = this._wikiId, PathPrefix = prefix, PrincipalId = user, PrincipalType = (int)PrincipalType.Persona, PermissionKey = Author };
        }

        private static WikiAcl PageGrant(WikiPage page, Guid user)
        {
            return new WikiAcl { Id = Guid.NewGuid(), WikiPageFK = page.Id, PrincipalId = user, PrincipalType = (int)PrincipalType.Persona, PermissionKey = Author };
        }

        private WikiAccessAuthorizationService Build(
            IEnumerable<WikiPage> pages,
            IEnumerable<WikiAcl> grants,
            bool authenticated = true,
            bool administrator = false)
        {
            IWikiAclRepository aclRepository = Substitute.For<IWikiAclRepository>();
            IWikiPageRepository pageRepository = Substitute.For<IWikiPageRepository>();
            IUserContextService userContextService = Substitute.For<IUserContextService>();
            IPrincipalContextFactory principalContextFactory = Substitute.For<IPrincipalContextFactory>();

            pageRepository.Query().Returns(pages.ToArray().AsAsyncQueryable());
            aclRepository.Query().Returns(grants.ToArray().AsAsyncQueryable());
            userContextService.IsAuthenticated.Returns(authenticated);
            userContextService.IsInRole(AuthorizationPolicyNames.SystemAdmin).Returns(administrator);
            principalContextFactory
                .BuildAsync(Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new SettingsPrincipalContext { UserId = authenticated ? this._caller : null }));

            return new WikiAccessAuthorizationService(
                aclRepository,
                pageRepository,
                userContextService,
                principalContextFactory,
                Substitute.For<IAppLogger>());
        }

        [Fact]
        public async Task WhenNoGrantExists_AndCallerIsSignedIn_ThenAccessIsDeniedBecauseTheDefaultIsClosed()
        {
            WikiPage page = this.Page("dev/notes");
            WikiAccessAuthorizationService service = this.Build(new[] { page }, Array.Empty<WikiAcl>());

            Assert.False(await service.IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
            Assert.False(await service.IsPagePermittedAsync(page.Id, WikiPermissionsGroup.Permissions.Read, CancellationToken.None));
            Assert.False(await service.IsWikiPermittedAsync(this._wikiId, WikiPermissionsGroup.Permissions.Read, CancellationToken.None));
        }

        [Fact]
        public async Task WhenNoGrantExists_AndCallerIsAnonymous_ThenAccessIsDenied()
        {
            WikiPage page = this.Page("dev/notes");
            WikiAccessAuthorizationService service = this.Build(new[] { page }, Array.Empty<WikiAcl>(), authenticated: false);

            Assert.False(await service.IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenAWikiGrantNamesAnotherUser_ThenTheCallerIsDenied_AndWhenItNamesTheCaller_ThenPermitted()
        {
            WikiPage page = this.Page("dev/notes");

            Assert.False(await this.Build(new[] { page }, new[] { this.WikiGrant(this._someoneElse) })
                .IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
            Assert.True(await this.Build(new[] { page }, new[] { this.WikiGrant(this._caller) })
                .IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenAGrantIsToEveryone_ThenAnySignedInCallerMatches_ButAnAnonymousCallerDoesNot()
        {
            WikiPage page = this.Page("dev/notes");
            WikiAcl everyone = this.WikiGrant(Guid.Empty, PrincipalType.Everyone);

            Assert.True(await this.Build(new[] { page }, new[] { everyone }).IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
            Assert.False(await this.Build(new[] { page }, new[] { everyone }, authenticated: false).IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenAGrantIsToAnonymous_ThenEvenAnAnonymousCallerMatches()
        {
            WikiPage page = this.Page("help/start");
            WikiAcl anonymous = this.WikiGrant(Guid.Empty, PrincipalType.Anonymous);

            Assert.True(await this.Build(new[] { page }, new[] { anonymous }, authenticated: false)
                .IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenAPageGrantNamesAnotherUser_ThenItBeatsAWikiGrantThatMatchesTheCaller()
        {
            WikiPage restricted = this.Page("guide/restricted");
            WikiPage open = this.Page("guide/open");

            WikiAccessAuthorizationService service = this.Build(
                new[] { restricted, open },
                new[] { this.WikiGrant(this._caller), PageGrant(restricted, this._someoneElse) });

            IReadOnlyDictionary<Guid, bool> permissions = await service.IsPagesPermittedAsync(
                new[] { restricted.Id, open.Id, Guid.NewGuid() },
                Author,
                CancellationToken.None);

            Assert.False(permissions[restricted.Id]);
            Assert.True(permissions[open.Id]);
        }

        [Fact]
        public async Task WhenANamespaceGrantNamesAnotherUser_ThenTheNamespaceIsRestrictedAndItsSiblingsAreNot()
        {
            WikiPage inside = this.Page("finance/budget/2026");
            WikiPage theNamespacePage = this.Page("finance");
            WikiPage sibling = this.Page("engineering/setup");
            WikiPage lookalike = this.Page("finance-archive/old");

            WikiAccessAuthorizationService service = this.Build(
                new[] { inside, theNamespacePage, sibling, lookalike },
                new[] { this.WikiGrant(this._caller), this.NamespaceGrant("finance", this._someoneElse) });

            IReadOnlyDictionary<Guid, bool> permissions = await service.IsPagesPermittedAsync(
                new[] { inside.Id, theNamespacePage.Id, sibling.Id, lookalike.Id },
                Author,
                CancellationToken.None);

            Assert.False(permissions[inside.Id]);
            Assert.False(permissions[theNamespacePage.Id]);
            Assert.True(permissions[sibling.Id]);
            Assert.True(permissions[lookalike.Id]);
        }

        [Fact]
        public async Task WhenNamespacesNest_ThenTheLongestMatchingPrefixDecides()
        {
            WikiPage deep = this.Page("a/b/c");
            WikiPage shallow = this.Page("a/x");

            WikiAccessAuthorizationService service = this.Build(
                new[] { deep, shallow },
                new[] { this.NamespaceGrant("a", this._someoneElse), this.NamespaceGrant("a/b", this._caller) });

            IReadOnlyDictionary<Guid, bool> permissions = await service.IsPagesPermittedAsync(
                new[] { deep.Id, shallow.Id },
                Author,
                CancellationToken.None);

            Assert.True(permissions[deep.Id]);
            Assert.False(permissions[shallow.Id]);
        }

        [Fact]
        public async Task WhenAPageGrantAndANamespaceGrantBothApply_ThenThePageGrantDecides()
        {
            WikiPage page = this.Page("finance/public-note");

            WikiAccessAuthorizationService service = this.Build(
                new[] { page },
                new[] { this.NamespaceGrant("finance", this._someoneElse), PageGrant(page, this._caller) });

            Assert.True(await service.IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenAPathHasNoPageYet_ThenItsNamespaceDecides()
        {
            WikiAccessAuthorizationService service = this.Build(
                Array.Empty<WikiPage>(),
                new[] { this.WikiGrant(this._caller), this.NamespaceGrant("finance", this._someoneElse) });

            Assert.False(await service.IsPathPermittedAsync(this._wikiId, "finance/new-page", Author, CancellationToken.None));
            Assert.True(await service.IsPathPermittedAsync(this._wikiId, "engineering/new-page", Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenAPathIsNotLegal_ThenItIsDenied()
        {
            WikiAccessAuthorizationService service = this.Build(Array.Empty<WikiPage>(), new[] { this.WikiGrant(this._caller) });

            Assert.False(await service.IsPathPermittedAsync(this._wikiId, "a/../b", Author, CancellationToken.None));
            Assert.False(await service.IsPathPermittedAsync(Guid.Empty, "a", Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenEvaluatingWikis_ThenOnlyWholeWikiGrantsCount_AndOtherScopesDoNotOpenTheRoot()
        {
            Guid wikiWithOnlyAPageGrant = Guid.NewGuid();
            Guid wikiWithOnlyANamespaceGrant = Guid.NewGuid();
            Guid wikiWithAWholeWikiGrant = Guid.NewGuid();

            List<WikiAcl> grants = new List<WikiAcl>
            {
                new WikiAcl { WikiPageFK = Guid.NewGuid(), PrincipalId = this._caller, PrincipalType = (int)PrincipalType.Persona, PermissionKey = Author },
                new WikiAcl { WikiFK = wikiWithOnlyANamespaceGrant, PathPrefix = "docs", PrincipalId = this._caller, PrincipalType = (int)PrincipalType.Persona, PermissionKey = Author },
                new WikiAcl { WikiFK = wikiWithAWholeWikiGrant, PrincipalId = this._caller, PrincipalType = (int)PrincipalType.Persona, PermissionKey = Author },
            };

            IReadOnlyDictionary<Guid, bool> permissions = await this.Build(Array.Empty<WikiPage>(), grants).IsWikisPermittedAsync(
                new[] { wikiWithOnlyAPageGrant, wikiWithOnlyANamespaceGrant, wikiWithAWholeWikiGrant },
                Author,
                CancellationToken.None);

            Assert.False(permissions[wikiWithOnlyAPageGrant]);
            Assert.False(permissions[wikiWithOnlyANamespaceGrant]);
            Assert.True(permissions[wikiWithAWholeWikiGrant]);
        }

        [Fact]
        public async Task WhenCallerIsAPlatformAdministrator_ThenEverythingThatExistsIsPermittedEvenWithNoGrant()
        {
            WikiPage page = this.Page("dev/notes");
            Guid missing = Guid.NewGuid();
            WikiAccessAuthorizationService service = this.Build(new[] { page }, Array.Empty<WikiAcl>(), administrator: true);

            IReadOnlyDictionary<Guid, bool> permissions = await service.IsPagesPermittedAsync(
                new[] { page.Id, missing },
                Author,
                CancellationToken.None);

            Assert.True(permissions[page.Id]);
            Assert.False(permissions[missing]);
            Assert.True(await service.IsWikiPermittedAsync(this._wikiId, Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenCallerIsNotSignedIn_ThenTheAdministratorOverrideDoesNotApply()
        {
            WikiPage page = this.Page("dev/notes");
            WikiAccessAuthorizationService service = this.Build(new[] { page }, Array.Empty<WikiAcl>(), authenticated: false, administrator: true);

            Assert.False(await service.IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
        }

        [Fact]
        public async Task WhenAGrantIsForADifferentPermission_ThenItDoesNotOpenThisOne()
        {
            WikiPage page = this.Page("dev/notes");
            WikiAcl readOnly = this.WikiGrant(this._caller);
            readOnly.PermissionKey = WikiPermissionsGroup.Permissions.Read;
            WikiAccessAuthorizationService service = this.Build(new[] { page }, new[] { readOnly });

            Assert.True(await service.IsPagePermittedAsync(page.Id, WikiPermissionsGroup.Permissions.Read, CancellationToken.None));
            Assert.False(await service.IsPagePermittedAsync(page.Id, Author, CancellationToken.None));
        }
    }
}
