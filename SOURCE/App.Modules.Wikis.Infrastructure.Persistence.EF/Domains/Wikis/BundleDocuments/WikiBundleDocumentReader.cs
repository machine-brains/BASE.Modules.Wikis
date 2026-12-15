using App.Modules.Sys.Infrastructure.Domains.ModuleBundles.Services.Implementations;
using App.Modules.Sys.Substrate.Domains.DefinitionLanguages.Models;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Services;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.BundleDocuments
{
    /// <summary>
    /// Reads the tree of a <c>wiki</c> bundle document into a <see cref="WikiBundleDocument"/>, reporting every shape
    /// problem it finds.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: one reader for shape (what is there, of what type) so the checker only has to judge meaning
    /// (valid path, allowed macro). A malformed document yields findings and a null result; it never throws.
    /// </para>
    /// <para>
    /// Constellation: findings use the bundle's diagnostic paths (<c>file#$.wiki.pages[2].path</c>) and the codes in
    /// <see cref="WikiBundleDiagnosticCodes"/>. Invariant: only the documented properties are accepted; any other one
    /// (a system flag, a record id) is an error, so a bundle cannot try to set what the platform decides.
    /// </para>
    /// </remarks>
    public static class WikiBundleDocumentReader
    {
        private static readonly HashSet<string> WikiProperties = new HashSet<string>(StringComparer.Ordinal)
        {
            "key", "title", "description", "culture", "pages",
        };

        private static readonly HashSet<string> PageProperties = new HashSet<string>(StringComparer.Ordinal)
        {
            "path", "title", "format", "body",
        };

        /// <summary>
        /// Reads the document.
        /// </summary>
        /// <param name="tree">The document's parsed tree.</param>
        /// <param name="root">The diagnostic root of the file, <c>file#$</c>.</param>
        /// <param name="diagnostics">Collector for findings.</param>
        /// <returns>The typed document, or null when the shape is too broken to read.</returns>
        public static WikiBundleDocument? Read(DefinitionTreeNode tree, string root, DefinitionDiagnostics diagnostics)
        {
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(diagnostics);

            if (tree.Kind != DefinitionTreeKind.Mapping
                || tree.Mapping is null
                || !tree.Mapping.TryGetValue("wiki", out DefinitionTreeNode? wikiNode)
                || wikiNode.Kind != DefinitionTreeKind.Mapping
                || wikiNode.Mapping is null)
            {
                ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.NotAWikiDocument, root, "A wiki document is a mapping with a 'wiki' mapping inside it.");
                return null;
            }

            string wikiRoot = root + ".wiki";
            RejectUnknownProperties(wikiNode.Mapping, WikiProperties, wikiRoot, diagnostics);

            string key = Scalar(wikiNode.Mapping, "key");
            string title = Scalar(wikiNode.Mapping, "title");
            string description = Scalar(wikiNode.Mapping, "description");
            string culture = Scalar(wikiNode.Mapping, "culture");

            List<WikiBundlePage> pages = new List<WikiBundlePage>();
            if (wikiNode.Mapping.TryGetValue("pages", out DefinitionTreeNode? pagesNode))
            {
                if (pagesNode.Kind != DefinitionTreeKind.Sequence || pagesNode.Sequence is null)
                {
                    ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PagesNotAList, wikiRoot + ".pages", "'pages' must be a list.");
                }
                else
                {
                    for (int index = 0; index < pagesNode.Sequence.Count; index++)
                    {
                        string pageRoot = wikiRoot + ".pages[" + index + "]";
                        DefinitionTreeNode pageNode = pagesNode.Sequence[index];
                        if (pageNode.Kind != DefinitionTreeKind.Mapping || pageNode.Mapping is null)
                        {
                            ModuleBundleDiagnosticPaths.AddError(diagnostics, WikiBundleDiagnosticCodes.PagePathInvalid, pageRoot, "A page is a mapping with a path, title, format and body.");
                            continue;
                        }

                        RejectUnknownProperties(pageNode.Mapping, PageProperties, pageRoot, diagnostics);
                        string format = Scalar(pageNode.Mapping, "format");
                        pages.Add(new WikiBundlePage(
                            Scalar(pageNode.Mapping, "path"),
                            Scalar(pageNode.Mapping, "title"),
                            format.Length == 0 ? WikiDomainConstants.DefaultContentFormatKey : format,
                            Scalar(pageNode.Mapping, "body").Replace("\r\n", "\n", StringComparison.Ordinal)));
                    }
                }
            }

            return new WikiBundleDocument(
                key,
                title,
                description,
                culture.Length == 0 ? WikiDomainConstants.NeutralCultureCode : culture,
                pages);
        }

        private static string Scalar(IReadOnlyDictionary<string, DefinitionTreeNode> mapping, string name)
        {
            return mapping.TryGetValue(name, out DefinitionTreeNode? node) && node.Kind == DefinitionTreeKind.Scalar
                ? node.Scalar ?? string.Empty
                : string.Empty;
        }

        private static void RejectUnknownProperties(
            IReadOnlyDictionary<string, DefinitionTreeNode> mapping,
            HashSet<string> allowed,
            string path,
            DefinitionDiagnostics diagnostics)
        {
            foreach (string name in mapping.Keys.Where(name => !allowed.Contains(name)).OrderBy(name => name, StringComparer.Ordinal))
            {
                ModuleBundleDiagnosticPaths.AddError(
                    diagnostics,
                    WikiBundleDiagnosticCodes.PropertyNotAllowed,
                    path + "." + name,
                    "'" + name + "' is not a property of a wiki document. The platform decides system content and record ids.");
            }
        }
    }
}
