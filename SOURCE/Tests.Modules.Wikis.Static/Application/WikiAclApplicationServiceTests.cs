using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Application.Domains.Wikis.Services;
using App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using NSubstitute;
using Tests.Modules.Wikis.Static.Helpers;

namespace Tests.Modules.Wikis.Static.Application
{
    /// <summary>
    /// Gate tests for access-grant administration: grants are authorisation rows, so reading and writing them
    /// demands the right to administer access at the grant's own scope (ADR-044 decision 5, D13).
    /// </summary>
    /// <remarks>
    /// Objective: prove no grant is listed or written for someone who cannot administer the wiki, namespace or page it
    /// names. Invariant: a denied caller causes no write; a grant names exactly one scope; a namespace is a normalised path.
    /// </remarks>
    [Trait(TestTraits.Mode, TestTraits.Modes.Static)]
    [Trait(TestTraits.Capability, TestTraits.Capabilities.Authorization)]
    [Trait(TestTraits.Quality, TestTraits.Iso25010.Security.Confidentiality)]
    public class WikiAclApplicationServiceTests
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private sealed class Harness
        {
            public ICrustStateRepository<WikiAcl> Repository { get; } = Substitute.For<ICrustStateRepository<WikiAcl>>();

            public IWikiAccessAuthorizationService Access { get; } = Substitute.For<IWikiAccessAuthorizationService>();

            public IObjectMappingService Mapper { get; } = Substitute.For<IObjectMappingService>();

            public WikiAclApplicationService Service() => new WikiAclApplicationService(this.Repository, this.Mapper, Substitute.For<IAppLogger>(), this.Access);
        }

        [Fact]
        public async Task WhenCallerCannotAdministerTheWiki_ThenTheGrantListIsRefusedAndNothingIsQueried()
        {
            Harness h = new Harness();
            Guid wikiId = Guid.NewGuid();
            h.Access.IsWikiPermittedAsync(wikiId, WikiPermissionsGroup.Permissions.AdministerAccess, Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));

            IReadOnlyList<WikiAclReadDto>? result = await h.Service().GetForWikiAsync(wikiId, Ct);

            Assert.Null(result);
            h.Repository.DidNotReceive().Query();
        }

        [Fact]
        public async Task WhenCallerAdministersTheWiki_ThenItsWikiAndNamespaceGrantsAreListed()
        {
            Harness h = new Harness();
            Guid wikiId = Guid.NewGuid();
            h.Access.IsWikiPermittedAsync(wikiId, WikiPermissionsGroup.Permissions.AdministerAccess, Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
            WikiAcl wide = new WikiAcl { Id = Guid.NewGuid(), WikiFK = wikiId, PermissionKey = "a" };
            WikiAcl scoped = new WikiAcl { Id = Guid.NewGuid(), WikiFK = wikiId, PathPrefix = "finance", PermissionKey = "b" };
            WikiAcl other = new WikiAcl { Id = Guid.NewGuid(), WikiFK = Guid.NewGuid(), PermissionKey = "c" };
            h.Repository.Query().Returns(new[] { wide, scoped, other }.AsAsyncQueryable());
            h.Mapper.Map<WikiAcl, WikiAclReadDto>(Arg.Any<WikiAcl>()).Returns(call => new WikiAclReadDto { Id = call.Arg<WikiAcl>().Id });

            IReadOnlyList<WikiAclReadDto>? result = await h.Service().GetForWikiAsync(wikiId, Ct);

            Assert.NotNull(result);
            Assert.Equal(2, result!.Count);
            Assert.DoesNotContain(result, r => r.Id == other.Id);
        }

        [Fact]
        public async Task WhenCallerCannotAdministerTheScope_ThenCreateIsDeniedBeforeAnythingIsWritten()
        {
            Harness h = new Harness();
            Guid wikiId = Guid.NewGuid();
            h.Access.IsPathPermittedAsync(wikiId, "finance", WikiPermissionsGroup.Permissions.AdministerAccess, Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => h.Service().CreateAsync(new WikiAclWriteDto { WikiFK = wikiId, PathPrefix = "finance", PermissionKey = "x" }, Ct));

            await h.Repository.DidNotReceive().CreateAsync(Arg.Any<WikiAcl>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task WhenAGrantNamesBothAWikiAndAPage_ThenItIsRefusedAsMalformed()
        {
            Harness h = new Harness();

            await Assert.ThrowsAsync<ArgumentException>(
                () => h.Service().CreateAsync(new WikiAclWriteDto { WikiFK = Guid.NewGuid(), WikiPageFK = Guid.NewGuid(), PermissionKey = "x" }, Ct));
            await Assert.ThrowsAsync<ArgumentException>(
                () => h.Service().CreateAsync(new WikiAclWriteDto { PermissionKey = "x" }, Ct));
        }

        [Theory]
        [InlineData("/finance")]
        [InlineData("finance/")]
        [InlineData("a/../b")]
        public async Task WhenANamespaceIsNotNormalised_ThenTheGrantIsRefused(string prefix)
        {
            Harness h = new Harness();

            await Assert.ThrowsAsync<ArgumentException>(
                () => h.Service().CreateAsync(new WikiAclWriteDto { WikiFK = Guid.NewGuid(), PathPrefix = prefix, PermissionKey = "x" }, Ct));
        }

        [Fact]
        public async Task WhenUpdatingAGrantThatDoesNotExist_ThenItIsRefusedLikeAForbiddenOne()
        {
            Harness h = new Harness();
            h.Repository.QueryById(Arg.Any<Guid>()).Returns(Array.Empty<WikiAcl>().AsAsyncQueryable());

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => h.Service().UpdateAsync(Guid.NewGuid(), new WikiAclWriteDto { WikiFK = Guid.NewGuid(), PermissionKey = "x" }, Ct));
        }
    }
}
