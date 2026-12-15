using App.Modules.Sys.Substrate.Domains.DefinitionLanguages.Models;
using App.Modules.Sys.Substrate.Domains.ModuleBundles.Models;
using App.Modules.Wikis.Infrastructure.Domains.Wikis.BundleDocuments;

namespace Tests.Modules.Wikis.Static.Domain
{
    /// <summary>
    /// Proves the wiki bundle document check: a good document is clean, and each rule gives its own stable code.
    /// </summary>
    /// <remarks>
    /// Objective: a third party's wiki pages are untrusted text. These tests hold the shape, the key and path rules and
    /// the macro allow-list, and prove a bundle cannot set a system flag or a record id.
    /// </remarks>
    public sealed class WikiBundleDocumentCheckerTests
    {
        private static DefinitionTreeNode Scalar(string value) => DefinitionTreeNode.CreateScalar(value);

        private static DefinitionTreeNode Map(params (string Key, DefinitionTreeNode Value)[] entries) =>
            DefinitionTreeNode.CreateMapping(entries.Select(entry => new KeyValuePair<string, DefinitionTreeNode>(entry.Key, entry.Value)));

        private static DefinitionTreeNode Page(string path, string title, string body, string? format = null)
        {
            List<(string, DefinitionTreeNode)> items = new List<(string, DefinitionTreeNode)>
            {
                ("path", Scalar(path)),
                ("title", Scalar(title)),
                ("body", Scalar(body)),
            };
            if (format is not null)
            {
                items.Add(("format", Scalar(format)));
            }

            return Map(items.ToArray());
        }

        private static DefinitionTreeNode WikiTree(string key, string title, params DefinitionTreeNode[] pages) =>
            Map(("wiki", Map(("key", Scalar(key)), ("title", Scalar(title)), ("pages", DefinitionTreeNode.CreateSequence(pages)))));

        private static ModuleBundleDocument Doc(string identity, DefinitionTreeNode tree) =>
            new ModuleBundleDocument("wiki/" + identity + ".wiki.yaml", ModuleBundleDocumentKind.Wiki, "wiki", "yaml", identity, "fp", tree);

        private static DefinitionDiagnostics Check(params ModuleBundleDocument[] documents)
        {
            ModuleBundleManifest manifest = new ModuleBundleManifest(1, "demo", "Demo", null, "1.0.0", []);
            ModuleBundleCheckContext context = new ModuleBundleCheckContext(new ModuleBundle(manifest, documents, "bnd1b:x"));
            DefinitionDiagnostics diagnostics = new DefinitionDiagnostics();
            WikiBundleDocumentChecker checker = new WikiBundleDocumentChecker();
            foreach (ModuleBundleDocument document in documents)
            {
                checker.Check(document, context, diagnostics);
            }

            return diagnostics;
        }

        private static IEnumerable<string> Codes(DefinitionDiagnostics diagnostics) => diagnostics.Items.Select(item => item.Code);

        [Fact]
        public void A_good_document_gives_no_findings()
        {
            DefinitionDiagnostics result = Check(Doc("guide", WikiTree("guide", "Guide", Page("start/first", "First", "# First\n\n::index\n\n:badge-success[ok]"))));

            Assert.Empty(result.Items);
        }

        [Fact]
        public void The_key_must_equal_the_file_name_and_follow_the_key_rules()
        {
            Assert.Contains(WikiBundleDiagnosticCodes.KeyInvalidOrMismatch, Codes(Check(Doc("guide", WikiTree("other", "Guide", Page("a", "A", "text"))))));
            Assert.Contains(WikiBundleDiagnosticCodes.KeyInvalidOrMismatch, Codes(Check(Doc("Bad Key", WikiTree("Bad Key", "Guide", Page("a", "A", "text"))))));
        }

        [Fact]
        public void A_duplicate_path_and_an_invalid_path_are_found()
        {
            DefinitionDiagnostics result = Check(Doc("guide", WikiTree("guide", "Guide", Page("a/b", "One", "x"), Page("a/b", "Two", "y"), Page("../up", "Three", "z"))));

            Assert.Contains(WikiBundleDiagnosticCodes.PagePathDuplicate, Codes(result));
            Assert.Contains(WikiBundleDiagnosticCodes.PagePathInvalid, Codes(result));
        }

        [Fact]
        public void A_missing_title_a_missing_body_an_unknown_format_and_a_long_body_are_found()
        {
            DefinitionDiagnostics result = Check(Doc("guide", WikiTree(
                "guide",
                "Guide",
                Page("a", string.Empty, "x"),
                Page("b", "B", string.Empty),
                Page("c", "C", "x", "html"),
                Page("d", "D", new string('x', WikiBundleDocumentChecker.MaxBodyLength + 1)))));

            Assert.Contains(WikiBundleDiagnosticCodes.PageTitleMissing, Codes(result));
            Assert.Contains(WikiBundleDiagnosticCodes.PageBodyMissing, Codes(result));
            Assert.Contains(WikiBundleDiagnosticCodes.PageFormatUnknown, Codes(result));
            Assert.Contains(WikiBundleDiagnosticCodes.PageBodyTooLong, Codes(result));
        }

        [Theory]
        [InlineData("::drawio[0f9c1a22-77aa-4c1e-9b0d-2f5a3c9e1b11]")]
        [InlineData("text\n\n::media[0f9c1a22-77aa-4c1e-9b0d-2f5a3c9e1b11]\n")]
        [InlineData("see :wiki[0f9c1a22-77aa-4c1e-9b0d-2f5a3c9e1b11/home]")]
        public void A_refused_macro_is_an_error(string body)
        {
            DefinitionDiagnostics result = Check(Doc("guide", WikiTree("guide", "Guide", Page("a", "A", body))));

            Assert.Contains(WikiBundleDiagnosticCodes.MacroNotAllowed, Codes(result));
        }

        [Fact]
        public void A_refused_macro_inside_fenced_code_is_only_text()
        {
            DefinitionDiagnostics result = Check(Doc("guide", WikiTree("guide", "Guide", Page("a", "A", "Syntax:\n\n```\n::drawio[x]\n```\n"))));

            Assert.Empty(result.Items);
        }

        [Fact]
        public void A_system_flag_or_a_record_id_cannot_be_set_by_a_document()
        {
            DefinitionTreeNode tree = Map(("wiki", Map(
                ("key", Scalar("guide")),
                ("title", Scalar("Guide")),
                ("isSystemContent", Scalar("true")),
                ("pages", DefinitionTreeNode.CreateSequence(new[]
                {
                    Map(("path", Scalar("a")), ("title", Scalar("A")), ("body", Scalar("x")), ("id", Scalar("0f9c1a22-77aa-4c1e-9b0d-2f5a3c9e1b11"))),
                })))));

            DefinitionDiagnostics result = Check(Doc("guide", tree));

            Assert.Equal(2, Codes(result).Count(code => code == WikiBundleDiagnosticCodes.PropertyNotAllowed));
        }

        [Fact]
        public void Two_documents_for_the_same_wiki_and_language_give_one_duplicate_finding()
        {
            ModuleBundleDocument first = new ModuleBundleDocument("wiki/guide.wiki.yaml", ModuleBundleDocumentKind.Wiki, "wiki", "yaml", "guide", "fp", WikiTree("guide", "Guide", Page("a", "A", "x")));
            ModuleBundleDocument second = new ModuleBundleDocument("wiki/guide.wiki.json", ModuleBundleDocumentKind.Wiki, "wiki", "json", "guide", "fp", WikiTree("guide", "Guide", Page("a", "A", "x")));

            DefinitionDiagnostics result = Check(first, second);

            Assert.Equal(1, Codes(result).Count(code => code == WikiBundleDiagnosticCodes.WikiDuplicate));
        }

        [Fact]
        public void A_document_that_is_not_a_wiki_mapping_gives_one_clear_finding_and_does_not_throw()
        {
            DefinitionDiagnostics result = Check(Doc("guide", Scalar("nonsense")));

            Assert.Equal(new[] { WikiBundleDiagnosticCodes.NotAWikiDocument }, Codes(result).ToArray());
        }
    }
}
