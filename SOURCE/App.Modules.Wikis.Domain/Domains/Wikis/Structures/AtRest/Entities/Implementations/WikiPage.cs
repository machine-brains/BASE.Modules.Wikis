using App.Modules.Sys.Shared.Domains.AccessControl.Constants;
using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Shared.Domains.Persistence.Models.Implementations.Base;
using App.Modules.Sys.Substrate.Domains.Models;
using App.Modules.Sys.Substrate.Domains.Models.Enums;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Sys.Shared.Domains.Access.Declarations;
using App.Modules.Sys.Shared.Domains.Access.Models.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations
{
    /// <summary>
    /// A <c>WikiPage</c> is one page of a <see cref="Wiki"/>: its address, its live (released) text and its
    /// publishing state.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: hold the page that readers see. History is not kept here: SQL Server temporal history records
    /// every earlier state of this row (ADR-044 decision 2), so the page carries no version rows, no version
    /// numbers and no pointer to a current version. The text is a column.
    /// </para>
    /// <para>
    /// Constellation: <see cref="WikiPageDraft"/> is the page's separate working copy (at most one). A save in
    /// <c>Draft</c> release mode writes the draft; Release copies the draft text here and deletes the draft.
    /// <see cref="LifecycleState"/> is the app-wide <see cref="RecordLifecycleState"/> and is a different thing
    /// from history: history answers "what did it say before", the state answers "may readers see it yet".
    /// Readers see only pages whose state is <c>Released</c>.
    /// </para>
    /// <para>
    /// Addressing is path-based: <see cref="Path"/> is the single source of truth and unique within the wiki;
    /// the namespace is its prefix and <see cref="Slug"/> its last segment. The tree is derived from paths, so
    /// there is no parent column to drift. A path can change (a move) without changing the page's identity,
    /// which is the page's GUID.
    /// </para>
    /// <para>
    /// Invariants: <see cref="ContentHash"/> is the SHA-256 of the body with line endings normalised to LF and
    /// is always recomputed by the server, never trusted from a request. <see cref="SeedHash"/> is the hash of
    /// the text a module bundle last shipped for this page, so a re-seed updates only pages nobody has edited.
    /// </para>
    /// </remarks>
    [ClassifiedByDefault(ClassificationLevelKeys.Confidential, "A business record; its creator and the cleared read it.")]
    [RecordActions(RecordKind.Document)]
    public class WikiPage : DefaultAggregateRootBase, IHasTitleAndDescription, IHasEnabled
    {
        /// <summary>FK to the owning <see cref="Wiki"/>.</summary>
        public Guid WikiFK { get; set; }

        /// <summary>
        /// The canonical full path of this page within its wiki (for example
        /// <c>engineering/onboarding/setup</c>), unique within the wiki.
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>The derived last segment of <see cref="Path"/>; not an independent authority.</summary>
        public string Slug { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Title { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Description { get; set; } = string.Empty;

        /// <inheritdoc />
        public bool Enabled { get; set; }

        /// <summary>The live Markdown (or other declared format) text that readers see.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>The declared content format of <see cref="Body"/> (for example <c>markdown</c>).</summary>
        public string ContentFormatKey { get; set; } = string.Empty;

        /// <summary>SHA-256 (lower-case hex) of <see cref="Body"/> with line endings normalised to LF.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>
        /// Publishing state, from the app-wide <see cref="RecordLifecycleState"/>: <c>Draft</c> (never released),
        /// <c>ForReview</c> or <c>Released</c>.
        /// </summary>
        public RecordLifecycleState LifecycleState { get; set; } = RecordLifecycleState.Draft;

        /// <summary>When this page was last released, or null if it never has been.</summary>
        public DateTime? ReleasedOnUtc { get; set; }

        /// <summary>The hash of the text a module bundle last shipped for this page, or null if none did.</summary>
        public string? SeedHash { get; set; }

        /// <summary>Whether the file copy of this page matches this row (system wikis only).</summary>
        public WikiMirrorState MirrorState { get; set; } = WikiMirrorState.NotMirrored;

        /// <summary>When the file copy was last read back and verified, or null.</summary>
        public DateTime? MirrorVerifiedOnUtc { get; set; }

        /// <summary>Navigation: the owning wiki.</summary>
        public Wiki? Wiki { get; set; }

        /// <summary>Navigation: the page's working copy, if one exists.</summary>
        public WikiPageDraft? Draft { get; set; }

        /// <summary>Navigation: media that belongs to this page only.</summary>
        public ICollection<WikiMedia> Media { get; set; } = new List<WikiMedia>();

        /// <summary>Navigation: page-scoped access grants that add to the wiki-wide grants.</summary>
        public ICollection<WikiAcl> Acls { get; set; } = new List<WikiAcl>();
    }
}
