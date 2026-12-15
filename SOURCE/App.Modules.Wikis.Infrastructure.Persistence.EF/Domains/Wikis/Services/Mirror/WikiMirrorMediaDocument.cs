namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>The content of a media item's sidecar <c>{media-guid}.yaml</c>.</summary>
    /// <remarks>
    /// Objective: describe a media file that cannot carry its own header. Constellation: written next to the bytes by
    /// the writer; the owner (page or wiki) is the folder it sits in. Invariant: <see cref="Id"/> equals the file stem.
    /// </remarks>
    public sealed class WikiMirrorMediaDocument
    {
        /// <summary>The media id.</summary>
        public Guid Id { get; set; }

        /// <summary>The IANA media type.</summary>
        public string MediaType { get; set; } = string.Empty;

        /// <summary>The SHA-256 of the bytes.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>The title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>For a draw.io render, the id of its source media, or null.</summary>
        public Guid? SourceMediaId { get; set; }
    }
}
