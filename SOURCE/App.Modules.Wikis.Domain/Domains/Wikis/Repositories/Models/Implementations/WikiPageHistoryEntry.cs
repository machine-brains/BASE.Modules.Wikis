using App.Modules.Sys.Substrate.Domains.Models.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Repositories.Models.Implementations
{
    /// <summary>
    /// One earlier state of a wiki page, read from SQL Server temporal history.
    /// </summary>
    /// <remarks>
    /// Objective: answer "what did this page say before?" without a version table of the wiki's own (ADR-044
    /// decision 2). Constellation: produced by <c>IWikiPageRepository.ListHistoryAsync</c> and
    /// <c>GetAsOfAsync</c>, mapped to a DTO by the application service. Invariant: a history entry is read-only;
    /// restoring one saves its text as a new current state through the ordinary save path and never writes to the
    /// history table.
    /// </remarks>
    public class WikiPageHistoryEntry
    {
        /// <summary>When this state became the page's state (UTC).</summary>
        public DateTime ValidFromUtc { get; set; }

        /// <summary>When this state was replaced (UTC); the maximum value for the current state.</summary>
        public DateTime ValidToUtc { get; set; }

        /// <summary>The page title in this state.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The page description in this state.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>The page text in this state.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>The declared format of the text.</summary>
        public string ContentFormatKey { get; set; } = string.Empty;

        /// <summary>The content hash of the text.</summary>
        public string ContentHash { get; set; } = string.Empty;

        /// <summary>The publishing state of the page in this state.</summary>
        public RecordLifecycleState LifecycleState { get; set; }

        /// <summary>The principal who last modified the page to reach this state, if known.</summary>
        public string ModifiedByPrincipalId { get; set; } = string.Empty;
    }
}
