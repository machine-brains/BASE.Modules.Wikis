using App.Modules.Sys.Shared.ObjectMaps.Models.Implementations.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;

namespace App.Modules.Wikis.Application.Domains.Wikis.Maps
{
    /// <summary>Maps the live fields of a <see cref="WikiPage"/> to the content read DTO.</summary>
    /// <remarks>
    /// Objective: the live projection. Constellation: <c>WikiPageApplicationService</c> overlays the draft and
    /// the caller's rights afterwards. Invariant: every field that depends on the caller or on the draft is
    /// ignored here so it can only be set by the service.
    /// </remarks>
    public class WikiPageToWikiPageContentReadDtoMap : ObjectMapBase<WikiPage, WikiPageContentReadDto>
    {
        /// <inheritdoc />
        protected override void ConfigureMapping()
        {
            this.CreateMap()
                .MapGuidId()
                .MapTitleAndDescription()
                .MapFrom(dest => dest.WikiFK, src => src.WikiFK)
                .MapFrom(dest => dest.Path, src => src.Path)
                .MapFrom(dest => dest.Slug, src => src.Slug)
                .MapFrom(dest => dest.ContentFormatKey, src => src.ContentFormatKey)
                .MapFrom(dest => dest.ContentHash, src => src.ContentHash)
                .MapFrom(dest => dest.Body, src => src.Body)
                .MapFrom(dest => dest.LifecycleState, src => src.LifecycleState)
                .MapFrom(dest => dest.ReleasedOnUtc, src => src.ReleasedOnUtc)
                .Ignore(dest => dest.HasContent)
                .Ignore(dest => dest.CanAuthor)
                .Ignore(dest => dest.CanRelease)
                .Ignore(dest => dest.HasDraft)
                .Ignore(dest => dest.IsDraft)
                .Ignore(dest => dest.DraftLifecycleState)
                .Ignore(dest => dest.IsDraftStale)
                .Ignore(dest => dest.CanSubmitForReview);
        }
    }
}
