using App.Modules.Sys.Substrate.Domains.Records.Models;
using App.Modules.Sys.Substrate.Domains.Models.Enums;

namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// A page as listed in a wiki's tree: address, labels, publishing state and the caller's rights.
    /// </summary>
    /// <remarks>
    /// Objective: one thin row per page for the tree, with no text. Constellation: readers receive only Released
    /// pages; an author also sees pages that are not yet released and whether a draft is open. Invariant: the
    /// flags are the current caller's, computed on the server.
    /// </remarks>
    public class WikiPageReadDto : WikiPageWriteDto, IAggregateRootDto
    {
        /// <summary>Whether the caller may author this page.</summary>
        public bool CanAuthor { get; set; }

        /// <summary>The page's publishing state.</summary>
        public RecordLifecycleState LifecycleState { get; set; }

        /// <summary>When the page was last released, or null.</summary>
        public DateTime? ReleasedOnUtc { get; set; }

        /// <summary>Whether a working copy is open (only ever true for a caller who may author).</summary>
        public bool HasDraft { get; set; }
    }
}
