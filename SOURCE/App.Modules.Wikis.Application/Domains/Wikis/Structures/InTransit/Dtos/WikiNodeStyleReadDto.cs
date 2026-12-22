using App.Modules.Sys.Substrate.Domains.Records.Models;
namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// Read DTO for <see cref="Domain.Domains.Wikis.Entities.Implementations.WikiNodeStyle"/>.
    /// Returned by GET endpoints and IQueryable projection.
    /// </summary>
    public class WikiNodeStyleReadDto : WikiNodeStyleWriteDto, IAggregatePartDto<WikiPageReadDto>
    {
    }
}
