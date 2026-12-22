using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Shared.Domains.Persistence.Models.Implementations.Base;
using App.Modules.Sys.Substrate.Domains.Models;
using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations
{
    /// <summary>
    /// A <c>WikiPageDraft</c> is the single working copy of a page that has not been released.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: let an author keep work in progress without hiding the released page from readers (ADR-044
    /// decision 3). Editing a Released page never changes what readers see until Release copies this draft's
    /// text to the page and deletes the draft.
    /// </para>
    /// <para>
    /// Constellation: at most one draft per <see cref="WikiPage"/> (unique on <see cref="WikiPageFK"/>).
    /// It is <b>not</b> temporal (<see cref="ITemporalHistoryOptOut"/>) because an editor saves a draft often
    /// and every save would otherwise add a history row; the history that matters is the live page's. For system
    /// wikis the draft is mirrored to <c>draft.yaml</c> in the page's folder so work in progress is not lost.
    /// </para>
    /// <para>
    /// Invariant: <see cref="BasedOnContentHash"/> is the live page's hash when the draft began; Release compares
    /// it with the live hash to warn when the live page changed in the meantime.
    /// </para>
    /// </remarks>
    public class WikiPageDraft : DefaultAggregatePartBase<WikiPage>, IHasTitleAndDescription, ITemporalHistoryOptOut
    {
        /// <summary>FK to the page this draft belongs to; unique.</summary>
        public Guid WikiPageFK { get; set; }

        /// <summary>
        /// True while a working copy exists. Release and discard clear the text and set this false rather than
        /// deleting the row, so the unique one-draft-per-page index and logical deletion never conflict and a
        /// later draft reuses the same row.
        /// </summary>
        public bool IsOpen { get; set; }

        /// <inheritdoc />
        public string Title { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Description { get; set; } = string.Empty;

        /// <summary>The draft text.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>The declared content format of <see cref="Body"/>.</summary>
        public string ContentFormatKey { get; set; } = string.Empty;

        /// <summary>SHA-256 (lower-case hex) of <see cref="Body"/> with line endings normalised to LF.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>
        /// The draft's own state: <c>Draft</c> while being written, <c>ForReview</c> once submitted when the wiki
        /// requires review. Saving a draft always resets it to <c>Draft</c>.
        /// </summary>
        public RecordLifecycleState LifecycleState { get; set; } = RecordLifecycleState.Draft;

        /// <summary>The live page's <c>ContentHash</c> when this draft was started (empty for a new page).</summary>
        public string BasedOnContentHash { get; set; } = string.Empty;

        /// <summary>Whether the file copy of this draft matches this row (system wikis only).</summary>
        public WikiMirrorState MirrorState { get; set; } = WikiMirrorState.NotMirrored;

        /// <summary>When the file copy was last read back and verified, or null.</summary>
        public DateTime? MirrorVerifiedOnUtc { get; set; }

        /// <summary>Navigation: the page this is a working copy of.</summary>
        public WikiPage? Page { get; set; }
    }
}
