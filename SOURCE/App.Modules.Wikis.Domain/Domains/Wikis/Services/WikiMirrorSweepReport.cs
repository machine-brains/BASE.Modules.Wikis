namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>The result of one sweep that compared every system-wiki record with its file.</summary>
    /// <remarks>
    /// Objective: let a person look instead of trusting (ADR-044, section 2.5). Constellation: produced by
    /// <see cref="IWikiMirrorWriter.SweepAsync"/>; the wiki settings page shows the counts. Invariant: counts are
    /// of records, one per page, draft or media item.
    /// </remarks>
    public sealed class WikiMirrorSweepReport
    {
        /// <summary>Whether mirroring is switched on and the contents root exists, so a sweep could run.</summary>
        public bool Available { get; set; }

        /// <summary>Records compared.</summary>
        public int Checked { get; set; }

        /// <summary>Records whose file already matched.</summary>
        public int InSync { get; set; }

        /// <summary>Records whose file was missing or behind and was rewritten from the database.</summary>
        public int Repaired { get; set; }

        /// <summary>Records whose file differs and was not overwritten, because someone changed the file.</summary>
        public int Conflicts { get; set; }

        /// <summary>Records that could not be written this time and stay pending.</summary>
        public int Pending { get; set; }

        /// <summary>The findings behind the counts.</summary>
        public List<WikiMirrorDiagnostic> Diagnostics { get; } = new List<WikiMirrorDiagnostic>();
    }
}
