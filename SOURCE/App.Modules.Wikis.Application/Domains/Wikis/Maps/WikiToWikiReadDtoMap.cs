using App.Modules.Sys.Shared.ObjectMaps.Models.Implementations.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;

namespace App.Modules.Wikis.Application.Domains.Wikis.Maps
{
    /// <summary>Maps a <see cref="Wiki"/> to its read DTO, including owner, language and release mode.</summary>
    /// <remarks>Objective: every property is mapped explicitly so a new wiki field cannot reach a client by accident. Invariant: read-only projection.</remarks>
    public class WikiToWikiReadDtoMap : ObjectMapBase<Wiki, WikiReadDto>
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
                .MapFrom(destination => destination.ClassificationLevelFK, source => source.ClassificationLevelFK);
        }
    }
}
