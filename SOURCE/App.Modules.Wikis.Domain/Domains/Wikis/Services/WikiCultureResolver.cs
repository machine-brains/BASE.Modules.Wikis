namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// Chooses which language of a wiki family to read, and says when it fell back.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: implement the resolution order of ADR-018F once (ADR-044 decision 4): the language asked for in
    /// the address, then the person's preferred language, then the workspace default, then the system default
    /// (configuration, never assumed to be English), then the neutral <c>und</c> wiki. Wikis of the same subject
    /// and key in different languages form a family with the same page paths.
    /// </para>
    /// <para>
    /// Constellation: called by <c>WikiPageApplicationService</c> before a page is read; the configured system
    /// default comes from <c>WikiConfigurationsGroup</c>. A tag also matches by its first subtag (<c>mi-NZ</c>
    /// matches a <c>mi</c> wiki). Invariant: pure; the result names a language that is in the family, or null when
    /// the family is empty.
    /// </para>
    /// </remarks>
    public static class WikiCultureResolver
    {
        /// <summary>The outcome of a resolution.</summary>
        /// <param name="CultureCode">The chosen language, or null when the family is empty.</param>
        /// <param name="IsFallback">True when the language asked for first was not available.</param>
        public readonly record struct Resolution(string? CultureCode, bool IsFallback);

        /// <summary>Resolves the language to read.</summary>
        /// <param name="available">The languages the family has.</param>
        /// <param name="requested">The language in the address, if any.</param>
        /// <param name="preferred">The person's preferred language, if any.</param>
        /// <param name="workspaceDefault">The workspace default language, if any.</param>
        /// <param name="systemDefault">The system default language.</param>
        public static Resolution Resolve(
            IReadOnlyCollection<string> available,
            string? requested,
            string? preferred,
            string? workspaceDefault,
            string? systemDefault)
        {
            ArgumentNullException.ThrowIfNull(available);

            string?[] order = { requested, preferred, workspaceDefault, systemDefault, Constants.WikiDomainConstants.NeutralCultureCode };
            string? first = order.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));

            foreach (string? candidate in order)
            {
                if (string.IsNullOrWhiteSpace(candidate))
                {
                    continue;
                }

                string? match = Match(available, candidate);
                if (match is not null)
                {
                    bool fallback = first is not null && Match(available, first) is null;
                    return new Resolution(match, fallback);
                }
            }

            return new Resolution(available.FirstOrDefault(), available.Count > 0);
        }

        private static string? Match(IReadOnlyCollection<string> available, string candidate)
        {
            string? exact = available.FirstOrDefault(a => string.Equals(a, candidate, StringComparison.OrdinalIgnoreCase));
            if (exact is not null)
            {
                return exact;
            }

            int dash = candidate.IndexOf('-', StringComparison.Ordinal);
            if (dash > 0)
            {
                string language = candidate[..dash];
                return available.FirstOrDefault(a => string.Equals(a, language, StringComparison.OrdinalIgnoreCase));
            }

            return null;
        }
    }
}
