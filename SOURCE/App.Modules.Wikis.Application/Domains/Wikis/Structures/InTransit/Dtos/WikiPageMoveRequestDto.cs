namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// A request to move a page, and every page beneath it, to a new path.
    /// </summary>
    /// <remarks>
    /// Objective: rename a page or a whole section without changing any page's identity. Constellation:
    /// <c>WikiPageApplicationService.MoveAsync</c>. Invariant: only paths change; a move never overwrites an
    /// existing page and never moves a mirror folder.
    /// </remarks>
    public class WikiPageMoveRequestDto
    {
        /// <summary>The wiki the pages belong to.</summary>
        public Guid WikiFK { get; set; }

        /// <summary>The current path of the page to move.</summary>
        public string FromPath { get; set; } = string.Empty;

        /// <summary>The new path.</summary>
        public string ToPath { get; set; } = string.Empty;
    }
}
