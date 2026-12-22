using App.Modules.Sys.Substrate.Domains.Records.Models;
using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Substrate.Domains.Models;

namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// The editable face of a <c>Wiki</c>: its key, title, description and enabled flag.
    /// </summary>
    /// <remarks>
    /// Objective: carry only what a wiki's administrator may change. Subject, language, release mode and the
    /// system-content flag are deliberately absent: they are fixed when a wiki is created through
    /// <see cref="WikiEnsureRequestDto"/> and never settable from a general write (ADR-044). Ownership: the
    /// application service decides who may write. Invariant: no property here can make a wiki system content.
    /// </remarks>
    public class WikiWriteDto : IHasGuidId, IHasKey, IHasTitleAndDescription, IHasEnabled, IAggregateRootDto
    {
        /// <summary>The classification level; when adding, none means the default of the record type.</summary>
        public Guid? ClassificationLevelFK { get; set; }

        /// <inheritdoc />
        public Guid Id { get; set; }

        /// <inheritdoc />
        public string Key { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Title { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Description { get; set; } = string.Empty;

        /// <inheritdoc />
        public bool Enabled { get; set; }
    }
}
