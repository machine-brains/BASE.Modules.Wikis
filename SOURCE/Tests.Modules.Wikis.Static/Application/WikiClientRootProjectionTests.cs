using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Application.Domains.Wikis.Services;
using App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using App.Modules.Sys.Application.Domains.Users.Context.Services;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using NSubstitute;
using Tests.Modules.Wikis.Static.Helpers;

namespace Tests.Modules.Wikis.Static.Application
{
    /// <summary>
    /// Verifies client-root projections include only readable Wikis and carry
    /// the server-authoritative root authoring capability.
    /// </summary>
    [Trait(TestTraits.Mode, TestTraits.Modes.Static)]
    [Trait(TestTraits.Capability, TestTraits.Capabilities.Authorization)]
    [Trait(TestTraits.Quality, TestTraits.Iso25010.FunctionalSuitability.Correctness)]
    public class WikiClientRootProjectionTests
    {
        [Fact]
        public async Task WhenListingClientRoots_ThenReadableRootsCarryAuthorCapability()
        {
            Guid readableWikiId = Guid.NewGuid();
            Guid hiddenWikiId = Guid.NewGuid();
            ICrustStateRepository<Wiki> repository = Substitute.For<ICrustStateRepository<Wiki>>();
            IObjectMappingService mapper = Substitute.For<IObjectMappingService>();
            WikiConfigurationsGroup configuration = new WikiConfigurationsGroup();
            IWikiAccessAuthorizationService accessAuthorizationService =
                Substitute.For<IWikiAccessAuthorizationService>();
            IAppLogger logger = Substitute.For<IAppLogger>();

            repository.Query().Returns(new[]
            {
                new Wiki
                {
                    Id = readableWikiId,
                    Key = "readable",
                    Title = "Readable",
                    Enabled = true,
                },
                new Wiki
                {
                    Id = hiddenWikiId,
                    Key = "hidden",
                    Title = "Hidden",
                    Enabled = true,
                },
            }.AsQueryable());
            mapper.ProjectTo<Wiki, WikiClientRootReadDto>(Arg.Any<IQueryable<Wiki>>())
                .Returns(new[]
                {
                    new WikiClientRootReadDto
                    {
                        Id = readableWikiId,
                        Key = "readable",
                        Title = "Readable",
                        Enabled = true,
                    },
                    new WikiClientRootReadDto
                    {
                        Id = hiddenWikiId,
                        Key = "hidden",
                        Title = "Hidden",
                        Enabled = true,
                    },
                }.AsAsyncQueryable());
            accessAuthorizationService
                .IsWikisPermittedAsync(
                    Arg.Any<IReadOnlyCollection<Guid>>(),
                    WikiPermissionsGroup.Permissions.Read,
                    Arg.Any<CancellationToken>())
                .Returns(Task.FromResult<IReadOnlyDictionary<Guid, bool>>(
                    new Dictionary<Guid, bool>
                    {
                        [readableWikiId] = true,
                        [hiddenWikiId] = false,
                    }));
            accessAuthorizationService
                .IsWikisPermittedAsync(
                    Arg.Any<IReadOnlyCollection<Guid>>(),
                    WikiPermissionsGroup.Permissions.Author,
                    Arg.Any<CancellationToken>())
                .Returns(Task.FromResult<IReadOnlyDictionary<Guid, bool>>(
                    new Dictionary<Guid, bool>
                    {
                        [readableWikiId] = true,
                        [hiddenWikiId] = false,
                    }));

            WikiApplicationService service = new WikiApplicationService(
                repository,
                mapper,
                configuration,
                accessAuthorizationService,
                Substitute.For<IWikiSubjectAuthorityRegistry>(),
                Substitute.For<IWikiAclRepository>(),
                Substitute.For<IUserContextService>(),
                logger);

            IReadOnlyList<WikiClientRootReadDto> roots = await service.GetClientRootsAsync(CancellationToken.None);

            WikiClientRootReadDto root = Assert.Single(roots);
            Assert.Equal(readableWikiId, root.Id);
            Assert.True(root.CanAuthor);
        }
    }
}
