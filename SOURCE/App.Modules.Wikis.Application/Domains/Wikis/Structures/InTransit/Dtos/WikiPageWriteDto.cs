using App.Modules.Sys.Substrate.Domains.Records.Models;
using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Substrate.Domains.Models;

namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// The page metadata a general write may carry.
    /// </summary>
    /// <remarks>
    /// Objective: describe a page's address and labels. Text, publishing state and mirror state are not here:
    /// text is saved through <see cref="WikiPageContentWriteDto"/> and the state changes only through the
    /// save, release and discard actions. Invariant: no field can change what readers see.
    /// </remarks>
    public class WikiPageWriteDto : IHasGuidId, IHasTitleAndDescription, IHasEnabled, IAggregateRootDto
    {
        /// <summary>The classification level; when adding, none means the default of the record type.</summary>
        public Guid? ClassificationLevelFK { get; set; }

        /// <inheritdoc />
        public Guid Id { get; set; }

        /// <summary>The owning wiki.</summary>
        public Guid WikiFK { get; set; }

        /// <summary>The page path within the wiki.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>The derived last segment of the path.</summary>
        public string Slug { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Title { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Description { get; set; } = string.Empty;

        /// <inheritdoc />
        public bool Enabled { get; set; }
    }
}
