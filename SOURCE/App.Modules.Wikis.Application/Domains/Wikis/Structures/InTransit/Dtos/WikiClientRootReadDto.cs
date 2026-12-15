namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// A wiki the caller may read, with the caller's authoring rights and, when a language was asked for, whether
    /// the wiki returned is a fallback.
    /// </summary>
    /// <remarks>
    /// Objective: one list item for a wiki directory and for a bound control. Constellation: produced by
    /// <c>IWikiApplicationService.GetClientRootsAsync</c> and <c>ResolveAsync</c>. Invariant: the rights are the
    /// current caller's, computed on the server, never trusted from a client.
    /// </remarks>
    public class WikiClientRootReadDto : WikiReadDto
    {
        /// <summary>Whether the caller may read this wiki.</summary>
        public bool CanRead { get; set; }

        /// <summary>Whether the caller may author pages in this wiki.</summary>
        public bool CanAuthor { get; set; }

        /// <summary>Whether the caller may release drafts in this wiki.</summary>
        public bool CanRelease { get; set; }

        /// <summary>
        /// True when the language asked for was not available and this wiki, from the same family, was returned
        /// instead (the client shows a "not yet translated" note).
        /// </summary>
        public bool IsCultureFallback { get; set; }
    }
}
