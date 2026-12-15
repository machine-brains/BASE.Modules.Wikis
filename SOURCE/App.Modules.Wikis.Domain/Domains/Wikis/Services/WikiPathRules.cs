using System.Text.RegularExpressions;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// Pure rules for page paths, wiki keys and language codes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: one place decides what a legal path, key and language code are, so the application service, the
    /// bundle checker and the mirror layout agree. The limits are not arbitrary: a wiki key of at most 32
    /// characters and a language code of at most 10 keep the longest mirror path inside Windows' 260-character
    /// limit (ADR-044, plan section 2.4).
    /// </para>
    /// <para>
    /// Constellation: <c>WikiPage.Path</c> is the single source of truth for addressing; <see cref="DeriveSlug"/>
    /// and <see cref="ParentPath"/> derive the rest. Invariant: a normalised path never starts or ends with a
    /// separator, never contains an empty, <c>.</c> or <c>..</c> segment, a backslash or a control character.
    /// </para>
    /// </remarks>
    public static partial class WikiPathRules
    {
        /// <summary>The longest wiki key.</summary>
        public const int MaxKeyLength = 32;

        /// <summary>The longest language code.</summary>
        public const int MaxCultureLength = 10;

        /// <summary>The longest page path (the column length).</summary>
        public const int MaxPathLength = 256;

        [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
        private static partial Regex KeyPattern();

        [GeneratedRegex("^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$", RegexOptions.CultureInvariant)]
        private static partial Regex CulturePattern();

        /// <summary>Whether a wiki key is legal: lower-case words joined by hyphens, at most 32 characters.</summary>
        /// <param name="key">The candidate key.</param>
        public static bool IsValidKey(string? key)
        {
            return !string.IsNullOrEmpty(key)
                && key.Length <= MaxKeyLength
                && KeyPattern().IsMatch(key);
        }

        /// <summary>Whether a language code is legal: <c>und</c> or a BCP-47 style tag of at most 10 characters.</summary>
        /// <param name="cultureCode">The candidate code.</param>
        public static bool IsValidCulture(string? cultureCode)
        {
            return !string.IsNullOrEmpty(cultureCode)
                && cultureCode.Length <= MaxCultureLength
                && CulturePattern().IsMatch(cultureCode);
        }

        /// <summary>
        /// Normalises a page path: trims blanks and separators and collapses repeated separators.
        /// </summary>
        /// <param name="path">The raw path.</param>
        /// <param name="normalised">The normalised path when legal.</param>
        /// <returns>True when the path is legal.</returns>
        public static bool TryNormalisePath(string? path, out string normalised)
        {
            normalised = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string[] segments = path.Trim().Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (segments.Length == 0)
            {
                return false;
            }

            foreach (string segment in segments)
            {
                if (segment is "." or ".."
                    || segment.Contains('\\', StringComparison.Ordinal)
                    || segment.Any(char.IsControl))
                {
                    return false;
                }
            }

            string joined = string.Join('/', segments);
            if (joined.Length > MaxPathLength)
            {
                return false;
            }

            normalised = joined;
            return true;
        }

        /// <summary>Gets the last segment of a normalised path.</summary>
        /// <param name="path">A normalised path.</param>
        public static string DeriveSlug(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            int last = path.LastIndexOf('/');
            return last >= 0 && last < path.Length - 1 ? path[(last + 1)..] : path;
        }

        /// <summary>Gets the parent path of a normalised path, or null for a top-level page.</summary>
        /// <param name="path">A normalised path.</param>
        public static string? ParentPath(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            int last = path.LastIndexOf('/');
            return last > 0 ? path[..last] : null;
        }
    }
}
