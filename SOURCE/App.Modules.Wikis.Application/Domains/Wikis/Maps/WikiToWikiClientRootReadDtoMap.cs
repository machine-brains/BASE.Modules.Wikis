using App.Modules.Sys.Shared.ObjectMaps.Models.Implementations.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;

namespace App.Modules.Wikis.Application.Domains.Wikis.Maps
{
    /// <summary>Maps a <see cref="Wiki"/> to the client directory item; the caller's rights are filled in by the service.</summary>
    /// <remarks>Objective: explicit mapping. Invariant: the rights and fallback flag are never mapped from the entity.</remarks>
    public class WikiToWikiClientRootReadDtoMap : ObjectMapBase<Wiki, WikiClientRootReadDto>
    {
        /// <inheritdoc />
        protected override void ConfigureMapping()
        {
            this.CreateMap()
                .MapGuidId()
                .MapKey()
                .MapTitleAndDescription()
                .MapEnabled()
                .MapFrom(dest => dest.SubjectKind, src => src.SubjectKind)
                .MapFrom(dest => dest.SubjectId, src => src.SubjectId)
                .MapFrom(dest => dest.CultureCode, src => src.CultureCode)
                .MapFrom(dest => dest.ReleaseMode, src => src.ReleaseMode)
                .MapFrom(dest => dest.RequiresReview, src => src.RequiresReview)
                .MapFrom(dest => dest.IsSystemContent, src => src.IsSystemContent)
                .Ignore(dest => dest.CanRead)
                .Ignore(dest => dest.CanAuthor)
                .Ignore(dest => dest.CanRelease)
                .Ignore(dest => dest.IsCultureFallback);
        }
    }
}
