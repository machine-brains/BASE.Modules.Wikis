using System.Text.RegularExpressions;
using App.Modules.Sys.Infrastructure.Domains.ModuleBundles.Services.Implementations;
using App.Modules.Sys.Substrate.Domains.DefinitionLanguages.Models;
using App.Modules.Sys.Substrate.Domains.ModuleBundles.Models;
using App.Modules.Sys.Substrate.Domains.ModuleBundles.Services;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.BundleDocuments
{
    /// <summary>
    /// Checks one <c>wiki</c> document of a module bundle: its shape, its keys and paths, and its text.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: a bundle's wiki pages are untrusted text that will be shown to people (plan decision D12), so they are
    /// vetted before a bundle is accepted. The checker is registered against the <c>Wiki</c> document kind through
    /// <see cref="IModuleBundleDocumentChecker"/>, so Sys needs no knowledge of wikis.
    /// </para>
    /// <para>
    /// Constellation: <see cref="WikiBundleDocumentReader"/> reads the shape; this class judges meaning, using the same
    /// <see cref="WikiPathRules"/> the live wiki uses so a bundle can never carry a page the wiki would refuse. Findings
    /// use the codes of <see cref="WikiBundleDiagnosticCodes"/>. Invariant: a pure function of the document and the
    /// bundle; it never throws for malformed input and never reads the database.
    /// </para>
    /// <para>
    /// Macro rule: a bundle page may use the page index (<c>::index</c>) and the core text macros. The diagram and media
    /// macros need media a text-only bundle cannot carry, and the wiki link reaches into other wikis, which stays refused
    /// until reviewed. The seeder applies the same rule again, so the allow-list cannot be skipped.
    /// </para>
    /// </remarks>
    public sealed class WikiBundleDocumentChecker : IModuleBundleDocumentChecker
    {
        /// <summary>The longest page body a bundle may carry, in characters.</summary>
        public const int MaxBodyLength = 200_000;

        private static readonly Regex BlockMacro = new Regex(
            @"^[ \t]*::(?<key>[a-zA-Z][a-zA-Z0-9_-]*)(?:\[[^\[\]\n]*\])?[ \t]*$",
            RegexOptions.Multiline | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        private static readonly Regex WikiLinkMacro = new Regex(
            @"(?<!:):wiki\[",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        private static readonly Regex Fence = new Regex(
            @"^[ \t]*```[\s\S]*?(?:^[ \t]*```[ \t]*$|(?![\s\S]))",
            RegexOptions.Multiline | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        private static readonly HashSet<string> RefusedBlockMacros = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "drawio", "media",
        };

        /// <inheritdoc />
        public ModuleBundleDocumentKind Kind => ModuleBundleDocumentKind.Wiki;

        /// <inheritdoc />
        public void Check(ModuleBundleDocument document, ModuleBundleCheckContext context, DefinitionDiagnostics diagnostics)
        {
            ArgumentNullException.ThrowIfNull(document);
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(diagnostics);

            string root = ModuleBundleDiagnosticPaths.Root(document.Path);
            WikiBundleDocument? wiki = WikiBundleDocumentReader.Read(document.Tree, root, diagnostics);
            if (wiki is null)
            {
                return;
            }

            string wikiRoot = root + ".wiki";
            if (!WikiPathRules.IsValidKey(wiki.Key) || !string.Equals(wiki.Key, document.Identity, StringComparison.Ordinal))
            {
                ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.KeyInvalidOrMismatch, wikiRoot + ".key", "The wiki key must be valid (letters, digits and hyphens, at most " + WikiPathRules.MaxKeyLength + " characters) and equal the file name '" + document.Identity + "'.");
            }

            if (string.IsNullOrWhiteSpace(wiki.Title))
            {
                ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.TitleMissing, wikiRoot + ".title", "A wiki needs a title.");
            }

            if (!WikiPathRules.IsValidCulture(wiki.CultureCode))
            {
                ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.CultureInvalid, wikiRoot + ".culture", "'" + wiki.CultureCode + "' is not a valid language code.");
            }

            this.CheckOtherDocumentsOfTheSameWiki(document, wiki, context, diagnostics, wikiRoot);
            CheckPages(wiki, diagnostics, wikiRoot);
        }

        private void CheckOtherDocumentsOfTheSameWiki(
            ModuleBundleDocument document,
            WikiBundleDocument wiki,
            ModuleBundleCheckContext context,
            DefinitionDiagnostics diagnostics,
            string wikiRoot)
        {
            foreach (ModuleBundleDocument other in context.Documents(ModuleBundleDocumentKind.Wiki))
            {
                if (string.Equals(other.Path, document.Path, StringComparison.Ordinal)
                    || string.Compare(other.Path, document.Path, StringComparison.Ordinal) > 0)
                {
                    // Report once, on the later file, so two documents give one finding.
                    continue;
                }

                DefinitionDiagnostics ignored = new DefinitionDiagnostics();
                WikiBundleDocument? otherWiki = WikiBundleDocumentReader.Read(other.Tree, ModuleBundleDiagnosticPaths.Root(other.Path), ignored);
                if (otherWiki is not null
                    && string.Equals(otherWiki.Key, wiki.Key, StringComparison.Ordinal)
                    && string.Equals(otherWiki.CultureCode, wiki.CultureCode, StringComparison.OrdinalIgnoreCase))
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.WikiDuplicate, wikiRoot + ".key", "'" + other.Path + "' already describes wiki '" + wiki.Key + "' in language '" + wiki.CultureCode + "'.");
                }
            }
        }

        private static void CheckPages(WikiBundleDocument wiki, DefinitionDiagnostics diagnostics, string wikiRoot)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < wiki.Pages.Count; index++)
            {
                WikiBundlePage page = wiki.Pages[index];
                string pageRoot = wikiRoot + ".pages[" + index + "]";

                if (!WikiPathRules.TryNormalisePath(page.Path, out string normalised))
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PagePathInvalid, pageRoot + ".path", "'" + page.Path + "' is not a valid page path.");
                }
                else if (!seen.Add(normalised))
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PagePathDuplicate, pageRoot + ".path", "The path '" + normalised + "' appears more than once.");
                }

                if (string.IsNullOrWhiteSpace(page.Title))
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PageTitleMissing, pageRoot + ".title", "A page needs a title.");
                }

                if (!string.Equals(page.Format, WikiDomainConstants.DefaultContentFormatKey, StringComparison.Ordinal))
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PageFormatUnknown, pageRoot + ".format", "Only '" + WikiDomainConstants.DefaultContentFormatKey + "' pages are supported in a bundle.");
                }

                if (string.IsNullOrWhiteSpace(page.Body))
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PageBodyMissing, pageRoot + ".body", "A page needs text.");
                }
                else if (page.Body.Length > MaxBodyLength)
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PageBodyTooLong, pageRoot + ".body", "A page may hold at most " + MaxBodyLength + " characters.");
                }
                else
                {
                    CheckMacros(page.Body, diagnostics, pageRoot + ".body");
                }
            }
        }

        /// <summary>
        /// Finds the macros a bundle page may not use, ignoring fenced code (where a page may show the syntax).
        /// </summary>
        /// <param name="body">The page text.</param>
        /// <param name="diagnostics">Collector for findings.</param>
        /// <param name="path">The diagnostic path of the body.</param>
        public static void CheckMacros(string body, DefinitionDiagnostics diagnostics, string path)
        {
            ArgumentNullException.ThrowIfNull(body);
            ArgumentNullException.ThrowIfNull(diagnostics);

            string outsideFences = Fence.Replace(body, string.Empty);
            foreach (string refused in FindRefusedMacros(outsideFences))
            {
                ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.MacroNotAllowed, path, "A bundle page may not use " + refused + ".");
            }
        }

        /// <summary>
        /// Lists, without duplicates, the refused macros written in text that has no fenced code.
        /// </summary>
        /// <param name="outsideFences">The page text without its fenced code.</param>
        /// <returns>Display names such as <c>::drawio</c> or <c>:wiki</c>.</returns>
        public static IReadOnlyList<string> FindRefusedMacros(string outsideFences)
        {
            ArgumentNullException.ThrowIfNull(outsideFences);

            List<string> found = new List<string>();
            foreach (Match match in BlockMacro.Matches(outsideFences))
            {
                string key = match.Groups["key"].Value;
                string display = "::" + key.ToLowerInvariant();
                if (RefusedBlockMacros.Contains(key) && !found.Contains(display))
                {
                    found.Add(display);
                }
            }

            if (WikiLinkMacro.IsMatch(outsideFences))
            {
                found.Add(":wiki");
            }

            return found;
        }
    }
}
