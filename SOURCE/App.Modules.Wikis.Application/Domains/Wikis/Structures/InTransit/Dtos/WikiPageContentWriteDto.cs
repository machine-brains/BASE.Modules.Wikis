namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// A request to save a page's text at a path, creating the page when it does not exist.
    /// </summary>
    /// <remarks>
    /// Objective: the one write shape for text. What a save does depends on the wiki's release mode: in
    /// <c>Direct</c> mode it replaces the live page; in <c>Draft</c> mode it replaces the working copy and the
    /// readers' page is unchanged until Release. Constellation: <c>WikiPageApplicationService.SaveAsync</c>.
    /// Invariant: the server computes the hash and decides the publishing state; neither is accepted from here.
    /// </remarks>
    public class WikiPageContentWriteDto
    {
        /// <summary>The wiki to save into.</summary>
        public Guid WikiFK { get; set; }

        /// <summary>The page path within the wiki.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>The page title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The page description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>The page text.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>The content format; empty means the configured default.</summary>
        public string ContentFormatKey { get; set; } = string.Empty;

        /// <summary>
        /// The content hash the editor loaded. When supplied and the live page has since changed, the save is
        /// refused with a conflict instead of overwriting someone else's edit.
        /// </summary>
        public string ExpectedContentHash { get; set; } = string.Empty;
    }
}
