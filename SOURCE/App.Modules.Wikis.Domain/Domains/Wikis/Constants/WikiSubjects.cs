using App.Modules.Sys.Substrate.Domains.Indexes;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Constants
{
    /// <summary>
    /// Deterministic subject ids for wikis whose owner has no stored id of its own.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the platform's own wikis and the wikis of modules are owned by subjects that are not rows in
    /// the Wikis module. Their ids are derived, never invented at run time, so a database rebuilt from
    /// <c>BASE.Contents</c> reconnects every wiki to the same owner (ADR-044 decision 12).
    /// </para>
    /// <para>
    /// Constellation: the seeder, the bundle consumer and the mirror layout all call these. A module's id comes
    /// from its bundle key, which is stable across uninstall and reinstall, never from an install instance.
    /// Invariant: the same inputs always give the same id.
    /// </para>
    /// </remarks>
    public static class WikiSubjects
    {
        /// <summary>The id of the single App subject that owns the platform's own wikis.</summary>
        public static readonly Guid AppSubjectId = DeterministicGuid.FromString("wiki-subject:app");

        /// <summary>Gets the subject id of a module from its bundle key.</summary>
        /// <param name="moduleKey">The module's bundle key.</param>
        public static Guid ForModule(string moduleKey)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(moduleKey);
            return DeterministicGuid.FromString("wiki-subject:module:" + moduleKey.Trim().ToLowerInvariant());
        }

        /// <summary>Gets the deterministic id of a seeded wiki of the App subject.</summary>
        /// <param name="key">The wiki key.</param>
        /// <param name="cultureCode">The language code.</param>
        public static Guid AppWikiId(string key, string cultureCode)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            return string.Equals(cultureCode, WikiDomainConstants.NeutralCultureCode, StringComparison.OrdinalIgnoreCase)
                ? DeterministicGuid.FromString(WikiDomainConstants.CrossLinkScheme + WikiDomainConstants.CrossLinkSeparator + key)
                : DeterministicGuid.FromString(WikiDomainConstants.CrossLinkScheme + WikiDomainConstants.CrossLinkSeparator + key + "." + cultureCode);
        }
    }
}
