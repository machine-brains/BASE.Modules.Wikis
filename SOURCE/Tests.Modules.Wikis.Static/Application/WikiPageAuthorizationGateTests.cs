using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Application.Domains.Wikis.Services;
using App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;
using NSubstitute;
using Tests.Modules.Wikis.Static.Helpers;

namespace Tests.Modules.Wikis.Static.Application
{
    /// <summary>
    /// Gate tests for the page write path of ADR-044: access is checked before anything is written, a save goes to
    /// the live page or the draft according to the wiki's release mode, Release is its own permission, and a reader
    /// never sees a page that is not released.
    /// </summary>
    /// <remarks>
    /// Objective: prove the order of checks and the separation of "what readers see" from "what an author is
    /// working on" without a database. Constellation: the service is built from substitutes for its repositories and
    /// the access service. Invariant: a denied caller causes no write; a draft save never changes the live page.
    /// </remarks>
    [Trait(TestTraits.Mode, TestTraits.Modes.Static)]
    [Trait(TestTraits.Capability, TestTraits.Capabilities.Authorization)]
    [Trait(TestTraits.Quality, TestTraits.Iso25010.FunctionalSuitability.Correctness)]
    public class WikiPageAuthorizationGateTests
    {
        private sealed class Harness
        {
            public ICrustStateRepository<WikiPage> Pages { get; } = Substitute.For<ICrustStateRepository<WikiPage>>();

            public IWikiPageRepository PageRepository { get; } = Substitute.For<IWikiPageRepository>();

            public IWikiRepository Wikis { get; } = Substitute.For<IWikiRepository>();

            public IWikiPageDraftRepository Drafts { get; } = Substitute.For<IWikiPageDraftRepository>();

            public IWikiAccessAuthorizationService Access { get; } = Substitute.For<IWikiAccessAuthorizationService>();

            public IObjectMappingService Mapper { get; } = Substitute.For<IObjectMappingService>();

            public Wiki Wiki { get; }

            public Harness(WikiReleaseMode mode, bool requiresReview = false, bool isSystem = false)
            {
                this.Wiki = new Wiki
                {
                    Id = Guid.NewGuid(),
                    Key = "help",
                    Enabled = true,
                    ReleaseMode = mode,
                    RequiresReview = requiresReview,
                    IsSystemContent = isSystem,
                };

                this.Wikis.QueryById(this.Wiki.Id).Returns(new[] { this.Wiki }.AsAsyncQueryable());
                this.Pages.UpdateAsync(Arg.Any<WikiPage>(), Arg.Any<CancellationToken>())
                    .Returns(call => Task.FromResult(call.Arg<WikiPage>()));
                this.Pages.CreateAsync(Arg.Any<WikiPage>(), Arg.Any<CancellationToken>())
                    .Returns(call => Task.FromResult(call.Arg<WikiPage>()));
                this.Drafts.UpdateAsync(Arg.Any<WikiPageDraft>(), Arg.Any<CancellationToken>())
                    .Returns(call => Task.FromResult(call.Arg<WikiPageDraft>()));
                this.Drafts.CreateAsync(Arg.Any<WikiPageDraft>(), Arg.Any<CancellationToken>())
                    .Returns(call => Task.FromResult(call.Arg<WikiPageDraft>()));
                this.Mapper.Map<WikiPage, WikiPageContentReadDto>(Arg.Any<WikiPage>())
                    .Returns(call =>
                    {
                        WikiPage page = call.Arg<WikiPage>();
                        return new WikiPageContentReadDto
                        {
                            Id = page.Id,
                            WikiFK = page.WikiFK,
                            Path = page.Path,
                            Title = page.Title,
                            Body = page.Body,
                            ContentHash = page.ContentHash,
                            LifecycleState = page.LifecycleState,
                        };
                    });
            }

            public WikiPage ExistingPage(RecordLifecycleState state, string body = "live")
            {
                WikiPage page = new WikiPage
                {
                    Id = Guid.NewGuid(),
                    WikiFK = this.Wiki.Id,
                    Path = "home",
                    Slug = "home",
                    Title = "Home",
                    Enabled = true,
                    Body = body,
                    ContentFormatKey = "markdown",
                    ContentHash = WikiContentHasher.ComputeHash(body),
                    LifecycleState = state,
                };

                this.Pages.Query().Returns(new[] { page }.AsAsyncQueryable());
                this.Pages.QueryById(page.Id).Returns(new[] { page }.AsAsyncQueryable());
                this.Pages.GetForUpdateAsync(page.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<WikiPage?>(page));
                return page;
            }

            public WikiPageDraft OpenDraft(WikiPage page, RecordLifecycleState state = RecordLifecycleState.Draft, string basedOn = "")
            {
                WikiPageDraft draft = new WikiPageDraft
                {
                    Id = Guid.NewGuid(),
                    WikiPageFK = page.Id,
                    IsOpen = true,
                    Title = "Draft title",
                    Body = "draft text",
                    ContentFormatKey = "markdown",
                    ContentHash = WikiContentHasher.ComputeHash("draft text"),
                    BasedOnContentHash = string.IsNullOrEmpty(basedOn) ? page.ContentHash : basedOn,
                    LifecycleState = state,
                };

                this.Drafts.Query().Returns(new[] { draft }.AsAsyncQueryable());
                this.Drafts.GetForUpdateAsync(draft.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<WikiPageDraft?>(draft));
                return draft;
            }

            public void Permit(WikiPage page, string permission, bool permitted)
            {
                this.Access.IsPagePermittedAsync(page.Id, permission, Arg.Any<CancellationToken>()).Returns(Task.FromResult(permitted));
            }

            public WikiPageApplicationService Service()
            {
                return new WikiPageApplicationService(
                    this.Pages,
                    this.PageRepository,
                    this.Wikis,
                    this.Drafts,
                    new WikiConfigurationsGroup(),
                    this.Access,
                    this.Mapper,
                    Substitute.For<IAppLogger>());
            }
        }

        private static WikiPageContentWriteDto Save(Guid wikiId, string body = "new text", string expectedHash = "")
        {
            return new WikiPageContentWriteDto { WikiFK = wikiId, Path = "home", Title = "Home", Body = body, ExpectedContentHash = expectedHash };
        }

        [Fact]
        public async Task WhenCreatingPage_AndCallerLacksAuthorGrantOnTheNamespace_ThenSaveIsDeniedBeforeAnythingIsWritten()
        {
            Harness h = new Harness(WikiReleaseMode.Direct);
            h.Pages.Query().Returns(Array.Empty<WikiPage>().AsAsyncQueryable());
            h.Drafts.Query().Returns(Array.Empty<WikiPageDraft>().AsAsyncQueryable());
            h.Access.IsPathPermittedAsync(h.Wiki.Id, "home", WikiPermissionsGroup.Permissions.Author, Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(false));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => h.Service().SaveContentAsync(Save(h.Wiki.Id), CancellationToken.None));

            await h.Pages.DidNotReceive().CreateAsync(Arg.Any<WikiPage>(), Arg.Any<CancellationToken>());
            await h.Drafts.DidNotReceive().CreateAsync(Arg.Any<WikiPageDraft>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task WhenUpdatingPage_AndCallerLacksAuthorGrantOnThePage_ThenSaveIsDeniedBeforeAnythingIsRead()
        {
            Harness h = new Harness(WikiReleaseMode.Direct);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released);
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, false);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => h.Service().SaveContentAsync(Save(h.Wiki.Id), CancellationToken.None));

            await h.Pages.DidNotReceive().GetForUpdateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
            await h.Pages.DidNotReceive().UpdateAsync(Arg.Any<WikiPage>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task WhenWikiIsUnknownOrDisabled_ThenSaveIsRefusedLikeAnyOtherDenial()
        {
            Harness h = new Harness(WikiReleaseMode.Direct);
            h.Wiki.Enabled = false;

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => h.Service().SaveContentAsync(Save(h.Wiki.Id), CancellationToken.None));
        }

        [Fact]
        public async Task WhenReleaseModeIsDirect_ThenASaveReplacesTheLivePageAndReleasesIt()
        {
            Harness h = new Harness(WikiReleaseMode.Direct);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "old");
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);
            h.Drafts.Query().Returns(Array.Empty<WikiPageDraft>().AsAsyncQueryable());

            await h.Service().SaveContentAsync(Save(h.Wiki.Id, "new text"), CancellationToken.None);

            Assert.Equal("new text", page.Body);
            Assert.Equal(WikiContentHasher.ComputeHash("new text"), page.ContentHash);
            Assert.Equal(RecordLifecycleState.Released, page.LifecycleState);
            Assert.NotNull(page.ReleasedOnUtc);
        }

        [Fact]
        public async Task WhenTheEditorsHashNoLongerMatchesTheLivePage_ThenSaveIsRefusedAsAConflictAndWritesNothing()
        {
            Harness h = new Harness(WikiReleaseMode.Direct);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "old");
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);

            await Assert.ThrowsAsync<WikiEditConflictException>(
                () => h.Service().SaveContentAsync(Save(h.Wiki.Id, "mine", expectedHash: "stale-hash"), CancellationToken.None));

            Assert.Equal("old", page.Body);
            await h.Pages.DidNotReceive().UpdateAsync(Arg.Any<WikiPage>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task WhenReleaseModeIsDraft_ThenASaveWritesTheDraftAndLeavesTheLivePageUntouched()
        {
            Harness h = new Harness(WikiReleaseMode.Draft);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "live text");
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);
            h.Drafts.Query().Returns(Array.Empty<WikiPageDraft>().AsAsyncQueryable());
            string liveHash = page.ContentHash;

            await h.Service().SaveContentAsync(Save(h.Wiki.Id, "work in progress"), CancellationToken.None);

            Assert.Equal("live text", page.Body);
            Assert.Equal(liveHash, page.ContentHash);
            await h.Pages.DidNotReceive().UpdateAsync(Arg.Any<WikiPage>(), Arg.Any<CancellationToken>());
            await h.Drafts.Received(1).CreateAsync(
                Arg.Is<WikiPageDraft>(d => d.IsOpen
                    && d.Body == "work in progress"
                    && d.BasedOnContentHash == liveHash
                    && d.LifecycleState == RecordLifecycleState.Draft),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task WhenTheWikiIsSystemContent_ThenASavedPageIsMarkedPendingMirror()
        {
            Harness h = new Harness(WikiReleaseMode.Direct, isSystem: true);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "old");
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);
            h.Drafts.Query().Returns(Array.Empty<WikiPageDraft>().AsAsyncQueryable());

            await h.Service().SaveContentAsync(Save(h.Wiki.Id), CancellationToken.None);

            Assert.Equal(WikiMirrorState.Pending, page.MirrorState);
        }

        [Fact]
        public async Task WhenTheWikiIsNotSystemContent_ThenASavedPageIsNeverMirrored()
        {
            Harness h = new Harness(WikiReleaseMode.Direct, isSystem: false);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "old");
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);
            h.Drafts.Query().Returns(Array.Empty<WikiPageDraft>().AsAsyncQueryable());

            await h.Service().SaveContentAsync(Save(h.Wiki.Id), CancellationToken.None);

            Assert.Equal(WikiMirrorState.NotMirrored, page.MirrorState);
        }

        [Fact]
        public async Task WhenCallerLacksReleasePermission_ThenReleaseIsDeniedAndNothingChanges()
        {
            Harness h = new Harness(WikiReleaseMode.Draft);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "live text");
            h.OpenDraft(page);
            h.Permit(page, WikiPermissionsGroup.Permissions.Release, false);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => h.Service().ReleaseAsync(page.Id, force: false, CancellationToken.None));

            Assert.Equal("live text", page.Body);
            await h.Pages.DidNotReceive().UpdateAsync(Arg.Any<WikiPage>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task WhenAReleasedDraftIsReleased_ThenItsTextBecomesTheLivePageAndTheDraftIsClosed()
        {
            Harness h = new Harness(WikiReleaseMode.Draft);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "live text");
            WikiPageDraft draft = h.OpenDraft(page);
            h.Permit(page, WikiPermissionsGroup.Permissions.Release, true);
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);

            await h.Service().ReleaseAsync(page.Id, force: false, CancellationToken.None);

            Assert.Equal("draft text", page.Body);
            Assert.Equal(RecordLifecycleState.Released, page.LifecycleState);
            Assert.False(draft.IsOpen);
            Assert.Equal(string.Empty, draft.Body);
        }

        [Fact]
        public async Task WhenTheLivePageChangedAfterTheDraftBegan_ThenReleaseIsAConflictUnlessForced()
        {
            Harness h = new Harness(WikiReleaseMode.Draft);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "live text");
            WikiPageDraft draft = h.OpenDraft(page, basedOn: "an-older-live-hash");
            h.Permit(page, WikiPermissionsGroup.Permissions.Release, true);
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);
            WikiPageApplicationService service = h.Service();

            await Assert.ThrowsAsync<WikiEditConflictException>(
                () => service.ReleaseAsync(page.Id, force: false, CancellationToken.None));
            Assert.Equal("live text", page.Body);
            Assert.True(draft.IsOpen);

            await service.ReleaseAsync(page.Id, force: true, CancellationToken.None);
            Assert.Equal("draft text", page.Body);
        }

        [Fact]
        public async Task WhenReviewIsRequired_ThenADraftThatHasNotBeenReviewedCannotBeReleased()
        {
            Harness h = new Harness(WikiReleaseMode.Draft, requiresReview: true);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "live text");
            h.OpenDraft(page, RecordLifecycleState.Draft);
            h.Permit(page, WikiPermissionsGroup.Permissions.Release, true);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => h.Service().ReleaseAsync(page.Id, force: false, CancellationToken.None));

            Assert.Equal("live text", page.Body);
        }

        [Fact]
        public async Task WhenAReaderAsksForAPageThatIsNotReleased_ThenTheyGetTheSameEmptyAnswerAsAMissingPage()
        {
            Harness h = new Harness(WikiReleaseMode.Draft);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Draft, "secret draft");
            h.Permit(page, WikiPermissionsGroup.Permissions.Read, true);
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, false);

            WikiPageContentReadDto? result = await h.Service().GetContentByPathAsync(h.Wiki.Id, "home", CancellationToken.None);

            Assert.NotNull(result);
            Assert.False(result!.HasContent);
            Assert.Equal(string.Empty, result.Body);
            Assert.Equal(Guid.Empty, result.Id);
            Assert.False(result.CanAuthor);
        }

        [Fact]
        public async Task WhenAnAuthorOpensAPageWithAnOpenDraft_ThenTheyGetTheDraftAndTheReaderStillGetsTheLiveText()
        {
            Harness h = new Harness(WikiReleaseMode.Draft);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released, "live text");
            h.OpenDraft(page);
            h.Permit(page, WikiPermissionsGroup.Permissions.Read, true);
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);
            h.Permit(page, WikiPermissionsGroup.Permissions.Release, true);

            WikiPageContentReadDto? asAuthor = await h.Service().GetContentByPathAsync(h.Wiki.Id, "home", CancellationToken.None);

            Assert.NotNull(asAuthor);
            Assert.True(asAuthor!.IsDraft);
            Assert.True(asAuthor.HasDraft);
            Assert.Equal("draft text", asAuthor.Body);

            h.Permit(page, WikiPermissionsGroup.Permissions.Author, false);
            WikiPageContentReadDto? asReader = await h.Service().GetContentByPathAsync(h.Wiki.Id, "home", CancellationToken.None);

            Assert.NotNull(asReader);
            Assert.False(asReader!.IsDraft);
            Assert.Equal("live text", asReader.Body);
        }

        [Fact]
        public async Task WhenMovingAPage_AndCallerCannotAuthorTheTarget_ThenNothingIsRenamed()
        {
            Harness h = new Harness(WikiReleaseMode.Direct);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released);
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);
            h.Access.IsPathPermittedAsync(h.Wiki.Id, "elsewhere", WikiPermissionsGroup.Permissions.Author, Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(false));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => h.Service().MoveAsync(
                    new WikiPageMoveRequestDto { WikiFK = h.Wiki.Id, FromPath = "home", ToPath = "elsewhere" },
                    CancellationToken.None));

            await h.PageRepository.DidNotReceive().RenamePathPrefixAsync(
                Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task WhenMovingAPageIntoItself_ThenTheMoveIsRefused()
        {
            Harness h = new Harness(WikiReleaseMode.Direct);
            WikiPage page = h.ExistingPage(RecordLifecycleState.Released);
            h.Permit(page, WikiPermissionsGroup.Permissions.Author, true);

            bool moved = await h.Service().MoveAsync(
                new WikiPageMoveRequestDto { WikiFK = h.Wiki.Id, FromPath = "home", ToPath = "home/child" },
                CancellationToken.None);

            Assert.False(moved);
        }
    }
}
