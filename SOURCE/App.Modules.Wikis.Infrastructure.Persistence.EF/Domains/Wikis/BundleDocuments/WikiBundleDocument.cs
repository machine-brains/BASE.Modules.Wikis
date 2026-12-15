namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.BundleDocuments
{
    /// <summary>
    /// One wiki as a module bundle ships it: its settings and its pages, text only.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the shape a bundle author writes in <c>wiki/&lt;key&gt;.wiki.yaml</c> (plan decision D12), read once
    /// into a typed form so the checker and the seeder never walk the raw tree twice.
    /// </para>
    /// <para>
    /// Constellation: <see cref="WikiBundleDocumentReader"/> builds it; <see cref="WikiBundleDocumentChecker"/> judges it.
    /// Invariant: nothing here can say a wiki is system content or name a record id. Both are decided by the platform
    /// (the loader knows the bundle is system-shipped; ids are derived from module, wiki and path).
    /// </para>
    /// </remarks>
    /// <param name="Key">The wiki key; equal to the file name.</param>
    /// <param name="Title">The wiki's title.</param>
    /// <param name="Description">The wiki's description, possibly empty.</param>
    /// <param name="CultureCode">The language code; <c>und</c> when the document names none.</param>
    /// <param name="Pages">The pages, in the order written.</param>
    public sealed record WikiBundleDocument(
        string Key,
        string Title,
        string Description,
        string CultureCode,
        IReadOnlyList<WikiBundlePage> Pages);

    /// <summary>
    /// One page of a bundle wiki.
    /// </summary>
    /// <param name="Path">The page path (namespace folders and a leaf), normalised.</param>
    /// <param name="Title">The page title.</param>
    /// <param name="Format">The content format key; <c>markdown</c> in version 1.</param>
    /// <param name="Body">The page text, with line feeds only.</param>
    public sealed record WikiBundlePage(string Path, string Title, string Format, string Body);
}
