namespace App.Modules.Wikis.Domain.Domains.Wikis.Enums
{
    /// <summary>
    /// How saving a page relates to publishing it, per wiki.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: separate "keep my work" from "let readers see it" (ADR-044 decision 3). Versioning is automatic
    /// and app-wide (SQL Server temporal history); publishing is a person's choice, and this setting says whether a
    /// save makes that choice implicitly.
    /// </para>
    /// <para>
    /// Constellation: read by <c>WikiPageApplicationService.SaveAsync</c> and <see cref="Services.WikiLifecycleRules"/>.
    /// Invariant: values are append-only; persisted as integers.
    /// </para>
    /// </remarks>
    public enum WikiReleaseMode
    {
        /// <summary>A save replaces the live page at once and the page becomes Released.</summary>
        Direct = 1,

        /// <summary>A save goes to the page's draft; a separate Release action publishes it.</summary>
        Draft = 2,
    }
}
