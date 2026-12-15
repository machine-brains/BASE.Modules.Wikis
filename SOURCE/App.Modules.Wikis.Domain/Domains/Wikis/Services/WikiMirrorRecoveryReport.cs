namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>The result of one restore from <c>BASE.Contents</c>.</summary>
    /// <remarks>
    /// Objective: say exactly what a restore did and what it refused, so a person can look. Constellation: produced
    /// by <see cref="IWikiMirrorRecovery.ImportMissingAsync"/>. Invariant: a conflict or an invalid file is reported
    /// and never resolved silently; the database always wins.
    /// </remarks>
    public sealed class WikiMirrorRecoveryReport
    {
        /// <summary>Whether recovery is switched on and the contents root exists.</summary>
        public bool Available { get; set; }

        /// <summary>Wikis found as files.</summary>
        public int WikisDiscovered { get; set; }

        /// <summary>Wikis imported because the database did not have them.</summary>
        public int WikisImported { get; set; }

        /// <summary>Pages imported because the database did not have them.</summary>
        public int PagesImported { get; set; }

        /// <summary>Drafts imported because the page had no open draft.</summary>
        public int DraftsImported { get; set; }

        /// <summary>Files moved to quarantine because they failed an identity check.</summary>
        public int Quarantined { get; set; }

        /// <summary>The findings behind the counts.</summary>
        public List<WikiMirrorDiagnostic> Diagnostics { get; } = new List<WikiMirrorDiagnostic>();
    }
}
