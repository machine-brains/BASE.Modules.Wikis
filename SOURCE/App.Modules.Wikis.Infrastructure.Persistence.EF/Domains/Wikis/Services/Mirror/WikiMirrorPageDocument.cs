namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>The content of a page's <c>current.yaml</c> or <c>draft.yaml</c>.</summary>
    /// <remarks>
    /// Objective: the file shape of ADR-044 section 2.4: <c>#wiki:</c> header comments for catalogue facts, then YAML
    /// with the text in a block scalar. Constellation: written by <see cref="WikiMirrorCodec.WritePage"/>, read by
    /// the recovery import and the sweep. Invariant: <see cref="Id"/> is the page's identity and equals the record
    /// folder's name; a draft has <see cref="DraftId"/> set and shares its page's <see cref="Id"/>.
    /// </remarks>
    public sealed class WikiMirrorPageDocument
    {
        /// <summary>The page id (the record folder's name).</summary>
        public Guid Id { get; set; }

        /// <summary>The wiki id.</summary>
        public Guid WikiId { get; set; }

        /// <summary>The page path (namespace plus leaf).</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>The publishing state name of the page, or of the draft for a draft file.</summary>
        public string State { get; set; } = string.Empty;

        /// <summary>When the page was last released (UTC), or null; the live file only.</summary>
        public DateTime? ReleasedOnUtc { get; set; }

        /// <summary>The draft id; set only for a draft file.</summary>
        public Guid? DraftId { get; set; }

        /// <summary>The live hash the draft began from; a draft file only.</summary>
        public string BasedOnContentHash { get; set; } = string.Empty;

        /// <summary>The content format.</summary>
        public string Format { get; set; } = string.Empty;

        /// <summary>The title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>The text.</summary>
        public string Body { get; set; } = string.Empty;
    }
}
