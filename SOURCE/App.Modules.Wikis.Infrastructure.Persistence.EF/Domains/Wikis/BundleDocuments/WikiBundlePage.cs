namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.BundleDocuments
{
    /// <summary>
    /// One page of a bundle wiki.
    /// </summary>
    /// <param name="Path">The page path (namespace folders and a leaf), normalised.</param>
    /// <param name="Title">The page title.</param>
    /// <param name="Format">The content format key; <c>markdown</c> in version 1.</param>
    /// <param name="Body">The page text, with line feeds only.</param>
    public sealed record WikiBundlePage(string Path, string Title, string Format, string Body);
}
