namespace App.Modules.Wikis.Application.Domains.Wikis.Services
{
    /// <summary>
    /// Raised when a save or release would overwrite a change the author has not seen.
    /// </summary>
    /// <remarks>
    /// Objective: protect against silently losing someone else's edit (ADR-044, F22). Constellation: thrown by
    /// <c>WikiPageApplicationService</c> when the hash the editor loaded no longer matches the live page, or when
    /// a draft is released over a live page that changed after the draft began; the REST layer maps it to
    /// HTTP 409 so the client can offer a merge or a forced release. Invariant: nothing was written when it is
    /// thrown.
    /// </remarks>
    public sealed class WikiEditConflictException : InvalidOperationException
    {
        /// <summary>Initialises a new instance of the <see cref="WikiEditConflictException"/> class.</summary>
        /// <param name="message">A plain-language description of the conflict.</param>
        public WikiEditConflictException(string message)
            : base(message)
        {
        }
    }
}
