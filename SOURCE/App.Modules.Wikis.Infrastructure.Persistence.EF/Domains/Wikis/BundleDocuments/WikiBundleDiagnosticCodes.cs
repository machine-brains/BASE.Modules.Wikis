namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.BundleDocuments
{
    /// <summary>
    /// The stable finding codes of the wiki bundle document check.
    /// </summary>
    /// <remarks>
    /// Objective: tooling and tests name a finding by its code, never by its wording. Invariant: codes are append-only;
    /// a code is never renumbered, reused or removed once released (the bundle contract's rule for every kind).
    /// </remarks>
    public static class WikiBundleDiagnosticCodes
    {
        /// <summary>The document is not a mapping with a <c>wiki</c> mapping inside it.</summary>
        public const string NotAWikiDocument = "WIKIB001";

        /// <summary>The wiki key is missing, invalid, or differs from the file name.</summary>
        public const string KeyInvalidOrMismatch = "WIKIB002";

        /// <summary>The wiki title is missing.</summary>
        public const string TitleMissing = "WIKIB003";

        /// <summary>The language code is not valid.</summary>
        public const string CultureInvalid = "WIKIB004";

        /// <summary><c>pages</c> is not a list.</summary>
        public const string PagesNotAList = "WIKIB005";

        /// <summary>A page path is missing or breaks the page path rules.</summary>
        public const string PagePathInvalid = "WIKIB006";

        /// <summary>Two pages of the document have the same path.</summary>
        public const string PagePathDuplicate = "WIKIB007";

        /// <summary>A page title is missing.</summary>
        public const string PageTitleMissing = "WIKIB008";

        /// <summary>A page names a content format other than markdown.</summary>
        public const string PageFormatUnknown = "WIKIB009";

        /// <summary>A page body is missing.</summary>
        public const string PageBodyMissing = "WIKIB010";

        /// <summary>A page body is longer than the cap.</summary>
        public const string PageBodyTooLong = "WIKIB011";

        /// <summary>A page body uses a macro that bundle pages may not use.</summary>
        public const string MacroNotAllowed = "WIKIB012";

        /// <summary>Two documents of the bundle describe the same wiki key and language.</summary>
        public const string WikiDuplicate = "WIKIB013";

        /// <summary>The document carries a property the format does not define (a system flag or an id, for example).</summary>
        public const string PropertyNotAllowed = "WIKIB014";
    }
}
