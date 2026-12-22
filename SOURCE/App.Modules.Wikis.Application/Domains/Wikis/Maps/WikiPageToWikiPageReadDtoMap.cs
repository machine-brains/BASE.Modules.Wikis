using App.Modules.Sys.Shared.ObjectMaps.Models.Implementations.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;

namespace App.Modules.Wikis.Application.Domains.Wikis.Maps
{
    /// <summary>Maps a <see cref="WikiPage"/> to a tree row.</summary>
    /// <remarks>Objective: thin, text-free rows. Invariant: the caller's rights and the open-draft flag are filled in by the service, never mapped from the entity.</remarks>
    public class WikiPageToWikiPageReadDtoMap : ObjectMapBase<WikiPage, WikiPageReadDto>
    {
        /// <inheritdoc />
        protected override void ConfigureMapping()
        {
            this.CreateMap()
                .MapGuidId()
                .MapTitleAndDescription()
                .MapEnabled()
                .MapFrom(dest => dest.WikiFK, src => src.WikiFK)
                .MapFrom(dest => dest.Path, src => src.Path)
                .MapFrom(dest => dest.Slug, src => src.Slug)
                .MapFrom(dest => dest.LifecycleState, src => src.LifecycleState)
                .MapFrom(dest => dest.ReleasedOnUtc, src => src.ReleasedOnUtc)
                .Ignore(dest => dest.CanAuthor)
                .Ignore(dest => dest.HasDraft)
                .MapFrom(destination => destination.ClassificationLevelFK, source => source.ClassificationLevelFK);
        }
    }
}
