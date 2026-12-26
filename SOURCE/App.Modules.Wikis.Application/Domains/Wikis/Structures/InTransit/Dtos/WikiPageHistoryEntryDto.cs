using App.Modules.Sys.Substrate.Domains.Models.Enums;

namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// One earlier state of a page, from the app-wide temporal history.
    /// </summary>
    /// <remarks>
    /// Objective: answer "what did this page say before?". Constellation: listed by
    /// <c>WikiPageApplicationService.GetHistoryAsync</c>; restoring one saves its text as a new draft or live
    /// page. Invariant: authors only, and read-only; the text is included so a client can compare and restore.
    /// </remarks>
    public class WikiPageHistoryEntryDto
    {
        /// <summary>When this state became the page's state (UTC).</summary>
        public DateTime ValidFromUtc { get; set; }

        /// <summary>When this state was replaced (UTC).</summary>
        public DateTime ValidToUtc { get; set; }

        /// <summary>The title in this state.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The description in this state.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>The text in this state.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>The declared format of the text.</summary>
        public string ContentFormatKey { get; set; } = string.Empty;

        /// <summary>The content hash of the text.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>The page's publishing state in this state.</summary>
        public RecordLifecycleState LifecycleState { get; set; }

        /// <summary>The name of whoever made the change, when recorded; their id is never given out.</summary>
        public string ModifiedByName { get; set; } = string.Empty;
    }
}
