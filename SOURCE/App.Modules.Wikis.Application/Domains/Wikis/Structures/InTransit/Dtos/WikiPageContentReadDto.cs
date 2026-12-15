using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Substrate.Domains.Models;
using App.Modules.Sys.Substrate.Domains.Models.Enums;

namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// One page with its text, as the current caller may see it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: a single read shape for the Wiki Player and editor. A reader receives the Released text. A
    /// caller who may author receives the open draft instead when there is one (<see cref="IsDraft"/>), with
    /// <see cref="LifecycleState"/> still describing the live page.
    /// </para>
    /// <para>
    /// Constellation: a page that does not exist, a page that is not yet released and a page the caller may not
    /// read all produce the same empty shape (<see cref="HasContent"/> false) for a reader, so existence is never
    /// revealed. Invariant: the hash is the server's; the client sends it back as the expected hash to detect an
    /// edit conflict.
    /// </para>
    /// </remarks>
    public class WikiPageContentReadDto : IHasGuidId, IHasTitleAndDescription
    {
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

        /// <summary>The declared content format of the text.</summary>
        public string ContentFormatKey { get; set; } = string.Empty;

        /// <summary>The content hash of the text returned.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>The text returned: the draft for an author with an open draft, otherwise the live text.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>Whether there is any text to show.</summary>
        public bool HasContent { get; set; }

        /// <summary>Whether the caller may author this page (or create it at this path).</summary>
        public bool CanAuthor { get; set; }

        /// <summary>Whether the caller may release this page's draft.</summary>
        public bool CanRelease { get; set; }

        /// <summary>The live page's publishing state.</summary>
        public RecordLifecycleState LifecycleState { get; set; }

        /// <summary>When the live page was last released, or null.</summary>
        public DateTime? ReleasedOnUtc { get; set; }

        /// <summary>Whether a working copy is open (author only).</summary>
        public bool HasDraft { get; set; }

        /// <summary>Whether <see cref="Body"/> is the draft rather than the live text.</summary>
        public bool IsDraft { get; set; }

        /// <summary>The draft's own state (Draft or ForReview) when a draft is open.</summary>
        public RecordLifecycleState? DraftLifecycleState { get; set; }

        /// <summary>Whether the live page changed after the draft began, which Release warns about.</summary>
        public bool IsDraftStale { get; set; }

        /// <summary>Whether the caller may submit the draft for review.</summary>
        public bool CanSubmitForReview { get; set; }
    }
}
