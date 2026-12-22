using App.Modules.Sys.Shared.ObjectMaps.Models.Implementations.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations;

namespace App.Modules.Wikis.Application.Domains.Wikis.Maps
{
    /// <summary>Maps the editable wiki fields onto a <see cref="Wiki"/>.</summary>
    /// <remarks>
    /// Objective: a general write can change a wiki's key, labels and enabled flag only. Invariant: the subject,
    /// language, release mode and the system-content flag are ignored explicitly, so a write can never set
    /// them (ADR-044).
    /// </remarks>
    public class WikiWriteDtoToWikiMap : ObjectMapBase<WikiWriteDto, Wiki>
    {
        /// <inheritdoc />
        protected override void ConfigureMapping()
        {
            this.CreateMap()
                .MapGuidId()
                .MapKey()
                .MapTitleAndDescription()
                .MapEnabled()
                .Ignore(dest => dest.SubjectKind)
                .Ignore(dest => dest.SubjectId)
                .Ignore(dest => dest.CultureCode)
                .Ignore(dest => dest.ReleaseMode)
                .Ignore(dest => dest.RequiresReview)
                .Ignore(dest => dest.IsSystemContent)
                .MapFrom(destination => destination.ClassificationLevelFK, source => source.ClassificationLevelFK);
        }
    }
}
