using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Shared.Domains.Persistence.Models.Implementations.Base;
using App.Modules.Sys.Substrate.Domains.Models;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations
{
    /// <summary>
    /// A <c>WikiMedia</c> row is an immutable handle to a media blob (an image, a draw.io source, a draw.io render)
    /// that belongs either to one page or to the whole wiki.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: keep media format-agnostic (bytes plus an IANA media type) and let it be shared. A row has
    /// exactly one owner: <see cref="WikiPageFK"/> (this page only) or <see cref="WikiFK"/> (every page of the
    /// wiki). The bytes are held by the object store under <see cref="BlobId"/>; blobs are never overwritten.
    /// </para>
    /// <para>
    /// Constellation: a draw.io diagram is two rows, a source and a render, joined by <see cref="SourceMediaFK"/>.
    /// For system wikis the bytes and a sidecar are mirrored into the owner's <c>media/</c> folder in
    /// <c>BASE.Contents</c>. Invariant: exactly one of <see cref="WikiPageFK"/> and <see cref="WikiFK"/> is set
    /// (a check constraint and the application service enforce it).
    /// </para>
    /// </remarks>
    public class WikiMedia : DefaultEntityBase, IHasTitleAndDescription, IAggregatePart<Wiki>, IAggregatePart<WikiPage>
    {
        /// <summary>FK to the owning page for page-scoped media; null for wiki-wide media.</summary>
        public Guid? WikiPageFK { get; set; }

        /// <summary>FK to the owning wiki for wiki-wide media; null for page-scoped media.</summary>
        public Guid? WikiFK { get; set; }

        /// <summary>Identifier of the immutable blob in the object store.</summary>
        public Guid BlobId { get; set; }

        /// <summary>The IANA media type of the blob, for example <c>image/png</c>.</summary>
        public string MediaType { get; set; } = string.Empty;

        /// <summary>SHA-256 of the blob bytes (lower-case hex), the integrity anchor.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>For a draw.io render, the id of its editable source row; otherwise null.</summary>
        public Guid? SourceMediaFK { get; set; }

        /// <inheritdoc />
        public string Title { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Description { get; set; } = string.Empty;

        /// <summary>Whether the file copy of this media matches this row (system wikis only).</summary>
        public WikiMirrorState MirrorState { get; set; } = WikiMirrorState.NotMirrored;

        /// <summary>Navigation: the owning page, for page-scoped media.</summary>
        public WikiPage? Page { get; set; }

        /// <summary>Navigation: the owning wiki, for wiki-wide media.</summary>
        public Wiki? Wiki { get; set; }

        /// <summary>Navigation: the source row of a draw.io render.</summary>
        public WikiMedia? Source { get; set; }
    }
}
