using App.Modules.Sys.Shared.Domains.Diagnostics;
using App.Modules.Sys.Infrastructure.Services;
using App.Modules.Sys.Shared.Domains.Media.Services;
using App.Modules.Sys.Shared.Domains.Persistence.ObjectStorage.Models.Enums;
using App.Modules.Sys.Shared.Domains.Persistence.ObjectStorage.Services;
using App.Modules.Sys.Shared.Domains.Persistence.Repositories;
using App.Modules.Wikis.Application.Domains.Wikis.Services;
using App.Modules.Wikis.Application.Domains.Wikis.Services.Implementations;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Permissions;
using NSubstitute;
using Tests.Modules.Wikis.Static.Helpers;

namespace Tests.Modules.Wikis.Static.Application
{
    /// <summary>
    /// Proves a diagram's editable source reaches only the people who edit (plan step P2.6b).
    /// </summary>
    /// <remarks>
    /// Objective: a reader of a page sees the picture, never the drawing behind it. The source holds everything the
    /// author drew, including parts the picture hides, so Read permission must not open it, neither as a handle nor
    /// as bytes. A reader is told "not found", the same answer as for a source that does not exist.
    /// </remarks>
    public class WikiMediaDiagramSourceAuthorOnlyTests
    {
        private readonly Guid _pageId = Guid.NewGuid();
        private readonly Guid _renderId = Guid.NewGuid();
        private readonly Guid _sourceId = Guid.NewGuid();

        private WikiMediaApplicationService BuildService(bool mayRead, bool mayAuthor, bool mayManageMedia, IObjectStorageService storage)
        {
            WikiMedia render = new WikiMedia
            {
                Id = this._renderId,
                WikiPageFK = this._pageId,
                BlobId = Guid.NewGuid(),
                MediaType = WikiDomainConstants.DrawioRenderMediaType,
                SourceMediaFK = this._sourceId,
                Title = "Architecture",
            };
            WikiMedia source = new WikiMedia
            {
                Id = this._sourceId,
                WikiPageFK = this._pageId,
                BlobId = Guid.NewGuid(),
                MediaType = WikiDomainConstants.DrawioSourceMediaType,
                Title = "Architecture",
            };

            ICrustStateRepository<WikiMedia> repository = Substitute.For<ICrustStateRepository<WikiMedia>>();
            repository.GetForUpdateAsync(this._renderId, Arg.Any<CancellationToken>()).Returns(Task.FromResult<WikiMedia?>(render));
            repository.GetForUpdateAsync(this._sourceId, Arg.Any<CancellationToken>()).Returns(Task.FromResult<WikiMedia?>(source));

            IObjectMappingService mapper = Substitute.For<IObjectMappingService>();
            mapper.Map<WikiMedia, WikiMediaReadDto>(Arg.Any<WikiMedia>())
                .Returns(call => new WikiMediaReadDto { Id = call.Arg<WikiMedia>().Id, MediaType = call.Arg<WikiMedia>().MediaType });

            IWikiAccessAuthorizationService access = Substitute.For<IWikiAccessAuthorizationService>();
            access.IsPagePermittedAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call => Task.FromResult(call.ArgAt<string>(1) switch
                {
                    var key when key == WikiPermissionsGroup.Permissions.Read => mayRead,
                    var key when key == WikiPermissionsGroup.Permissions.Author => mayAuthor,
                    var key when key == WikiPermissionsGroup.Permissions.ManageMedia => mayManageMedia,
                    _ => false,
                }));

            return new WikiMediaApplicationService(
                repository,
                mapper,
                Substitute.For<IAppLogger>(),
                Substitute.For<IMediaUploadInfrastructureService>(),
                storage,
                access,
                WikiMediaTestRepositories.Wiki(),
                WikiMediaTestRepositories.Pages());
        }

        [Fact]
        public async Task WhenCallerCanOnlyRead_ThenTheDiagramSourceHandleIsNotReturned()
        {
            WikiMediaApplicationService service = this.BuildService(true, false, false, Substitute.For<IObjectStorageService>());

            Assert.Null(await service.GetDiagramSourceAsync(this._renderId, CancellationToken.None));
        }

        [Fact]
        public async Task WhenCallerCanOnlyRead_ThenTheSourceBytesAreNotReturnedButTheRenderBytesAre()
        {
            IObjectStorageService storage = Substitute.For<IObjectStorageService>();
            storage.DownloadAsync(Arg.Any<StorageContainerType>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call => Task.FromResult<Stream>(new MemoryStream(new byte[] { 1 })));
            WikiMediaApplicationService service = this.BuildService(true, false, false, storage);

            Assert.Null(await service.GetMediaBytesAsync(this._sourceId, CancellationToken.None));
            Assert.Null(await service.GetMediaForDeliveryAsync(this._sourceId, CancellationToken.None));
            Assert.NotNull(await service.GetMediaBytesAsync(this._renderId, CancellationToken.None));
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public async Task WhenCallerCanAuthorOrManageMedia_ThenTheSourceIsReturned(bool mayAuthor, bool mayManageMedia)
        {
            IObjectStorageService storage = Substitute.For<IObjectStorageService>();
            storage.DownloadAsync(Arg.Any<StorageContainerType>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call => Task.FromResult<Stream>(new MemoryStream(new byte[] { 1 })));
            WikiMediaApplicationService service = this.BuildService(true, mayAuthor, mayManageMedia, storage);

            WikiMediaReadDto? handle = await service.GetDiagramSourceAsync(this._renderId, CancellationToken.None);

            Assert.NotNull(handle);
            Assert.Equal(this._sourceId, handle!.Id);
            Assert.NotNull(await service.GetMediaBytesAsync(this._sourceId, CancellationToken.None));
        }
    }
}
