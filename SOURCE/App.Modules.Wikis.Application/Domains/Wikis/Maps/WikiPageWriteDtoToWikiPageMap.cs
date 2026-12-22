using App.Modules.Sys.Shared.ObjectMaps.Models.Implementations.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;

namespace App.Modules.Wikis.Application.Domains.Wikis.Maps
{
    /// <summary>Maps page metadata onto a <see cref="WikiPage"/>.</summary>
    /// <remarks>
    /// Objective: metadata only. Invariant: the text, hash, publishing state and mirror state are ignored
    /// explicitly, so a metadata write can never change what readers see.
    /// </remarks>
    public class WikiPageWriteDtoToWikiPageMap : ObjectMapBase<WikiPageWriteDto, WikiPage>
    {
        /// <inheritdoc />
        protected override void ConfigureMapping()
        {
            this.CreateMap()
                .MapGuidId()
                .MapTitleAndDescription()
                .MapEnabled()
                .MapFrom(dest => dest.WikiFK, src => src.WikiFK)
                .MapFrom(dest => dest.Slug, src => src.Slug)
                .Ignore(dest => dest.Path)
                .Ignore(dest => dest.Body)
                .Ignore(dest => dest.ContentFormatKey)
                .Ignore(dest => dest.ContentHash)
                .Ignore(dest => dest.LifecycleState)
                .Ignore(dest => dest.ReleasedOnUtc)
                .Ignore(dest => dest.SeedHash)
                .Ignore(dest => dest.MirrorState)
                .Ignore(dest => dest.MirrorVerifiedOnUtc)
                .MapFrom(destination => destination.ClassificationLevelFK, source => source.ClassificationLevelFK);
        }
    }
}
