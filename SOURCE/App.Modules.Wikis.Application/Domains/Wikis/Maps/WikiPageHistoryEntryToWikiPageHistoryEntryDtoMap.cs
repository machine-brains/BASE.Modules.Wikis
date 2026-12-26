using App.Modules.Sys.Shared.ObjectMaps.Models.Implementations.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Repositories.Models.Implementations;

namespace App.Modules.Wikis.Application.Domains.Wikis.Maps
{
    /// <summary>Maps a temporal history entry to its DTO.</summary>
    /// <remarks>Objective: explicit mapping of every history field. Invariant: read-only projection.</remarks>
    public class WikiPageHistoryEntryToWikiPageHistoryEntryDtoMap : ObjectMapBase<WikiPageHistoryEntry, WikiPageHistoryEntryDto>
    {
        /// <inheritdoc />
        protected override void ConfigureMapping()
        {
            this.CreateMap()
                .MapFrom(dest => dest.ValidFromUtc, src => src.ValidFromUtc)
                .MapFrom(dest => dest.ValidToUtc, src => src.ValidToUtc)
                .MapFrom(dest => dest.Title, src => src.Title)
                .MapFrom(dest => dest.Description, src => src.Description)
                .MapFrom(dest => dest.Body, src => src.Body)
                .MapFrom(dest => dest.ContentFormatKey, src => src.ContentFormatKey)
                .MapFrom(dest => dest.ContentHash, src => src.ContentHash)
                .MapFrom(dest => dest.LifecycleState, src => src.LifecycleState)
                // Filled by the service from the membership rules; the stored id stays on the server.
                .Ignore(dest => dest.ModifiedByName);
        }
    }
}
