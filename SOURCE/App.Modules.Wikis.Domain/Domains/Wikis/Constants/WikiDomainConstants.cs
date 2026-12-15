namespace App.Modules.Wikis.Domain.Domains.Wikis.Constants
{
    /// <summary>
    /// Fixed, non-configurable domain constants for the Wikis module.
    /// </summary>
    /// <remarks>
    /// <para>
    /// These are the shipped defaults and structural literals of the wiki
    /// domain. Where a value is administrator-overridable, the corresponding
    /// default here is reused as the seed default on
    /// <see cref="Configuration.Implementations.WikiConfigurationsGroup"/> so the
    /// shipped default and the config default never drift apart.
    /// </para>
    /// </remarks>
    public static class WikiDomainConstants
    {
        /// <summary>
        /// The default name of the index/root document within a folder, with no
        /// file extension. The extension is implied by the content-format parser
        /// (e.g. a markdown parser resolves <c>home</c> to <c>home.md</c>), so
        /// the stored slug stays format-neutral.
        /// </summary>
        public const string DefaultRootDocumentName = "home";

        /// <summary>
        /// The default content-format key applied to new page versions when none
        /// is supplied, per the ADR-018E content-format DSL.
        /// </summary>
        public const string DefaultContentFormatKey = "markdown";

        /// <summary>
        /// The separator used between segments of a wiki page path
        /// (e.g. <c>a/b/c</c>).
        /// </summary>
        public const string PathSegmentSeparator = "/";

        /// <summary>
        /// The separator used in <c>wiki:{key}:{slug}</c> cross-link tokens.
        /// </summary>
        public const string CrossLinkSeparator = ":";

        /// <summary>
        /// The scheme prefix identifying a wiki cross-link token
        /// (<c>wiki:{key}:{slug}</c>).
        /// </summary>
        public const string CrossLinkScheme = "wiki";

        /// <summary>
        /// The container-relative path prefix under which wiki media blobs are
        /// stored in the object store, e.g. <c>wikis/media/{blobId}.{ext}</c>.
        /// <para>
        /// The path is always recomputable from the immutable <c>BlobId</c>
        /// (ADR-018), so it is never persisted as a separate column — the
        /// <c>Guid</c> stays the single canonical identity and the storage path
        /// is derived on demand.
        /// </para>
        /// </summary>
        public const string MediaBlobPathPrefix = "wikis/media";

        /// <summary>
        /// The neutral file extension applied to a media blob path when the
        /// media (MIME) type does not map to a known, explicit extension.
        /// <para>
        /// Deliberately conservative: the extension is for storage-path
        /// readability only; the authoritative content type is the stored
        /// <c>MediaType</c> on the handle, never the path suffix.
        /// </para>
        /// </summary>
        public const string MediaBlobFallbackExtension = "bin";

        /// <summary>
        /// The shipped default for how the draw.io diagram editor application is
        /// sourced, reused as the seed default on
        /// <see cref="Configuration.Implementations.WikiConfigurationsGroup.DrawioEditorSourceMode"/>.
        /// <para>
        /// <c>Remote</c> by design: the governance-sensitive concern is local
        /// storage of content, not loading the editor from a hosted origin, so
        /// the default avoids forcing every deployment to self-host the editor
        /// assets. Deployments that must keep the editor on-premise switch to
        /// <see cref="Enums.DrawioEditorSourceMode.SelfHosted"/> and repoint
        /// <see cref="DefaultDrawioEditorBaseUrl"/>.
        /// </para>
        /// </summary>
        public const string DefaultDrawioEditorSourceMode = nameof(Enums.DrawioEditorSourceMode.Remote);

        /// <summary>
        /// The shipped default base URL of the draw.io editor application used
        /// when <see cref="DefaultDrawioEditorSourceMode"/> is <c>Remote</c>.
        /// <para>
        /// Points at the canonical draw.io embed host. A self-hosted deployment
        /// repoints this to its in-house editor origin without any other change,
        /// because the editor source and the diagram-content storage location are
        /// independent concerns.
        /// </para>
        /// </summary>
        public const string DefaultDrawioEditorBaseUrl = "https://embed.diagrams.net/";

        /// <summary>
        /// The reference-token scheme identifying an embedded draw.io diagram in
        /// authored wiki content (<c>drawio:{id}</c>).
        /// <para>
        /// Kept format-neutral and stable (the immutable handle id, never a
        /// volatile URL) so authored diagrams survive infra/route moves and the
        /// future Phase J source-tree round-trip with no token migration — the
        /// same discipline as the <c>media:</c> scheme.
        /// </para>
        /// </summary>
        public const string DrawioReferenceScheme = "drawio";

        /// <summary>
        /// The IANA media (MIME) type of a draw.io diagram <em>source</em>
        /// artifact: the native, round-trippable <c>mxfile</c> XML the editor
        /// loads and saves.
        /// <para>
        /// A diagram is persisted as a two-artifact pair (ADR-018, §10 of the
        /// body-storage implementation note): an editable source in this type
        /// plus a flattened render in <see cref="DrawioRenderMediaType"/>. The
        /// render is what authored content displays; the source is what the
        /// editor reopens for edit, resolved by following the render handle's
        /// source link. Storing the native source — rather than a derived form —
        /// keeps diagrams losslessly re-editable across the future Phase J
        /// source-tree round-trip.
        /// </para>
        /// </summary>
        public const string DrawioSourceMediaType = "application/vnd.jgraph.mxfile";

        /// <summary>
        /// The IANA media (MIME) type of a draw.io diagram <em>render</em>
        /// artifact: the flattened, display-ready SVG produced from the
        /// <see cref="DrawioSourceMediaType"/> source.
        /// <para>
        /// SVG is chosen so diagrams stay crisp at any zoom and remain
        /// inline-displayable without the editor present. This is the artifact a
        /// <c>drawio:{id}</c> token (see <see cref="DrawioReferenceScheme"/>)
        /// resolves to for display; the editable source is reached from it via
        /// the render handle's source link.
        /// </para>
        /// </summary>
        public const string DrawioRenderMediaType = "image/svg+xml";


        /// <summary>The language code of a language-neutral wiki (the same word the Views mirror uses).</summary>
        public const string NeutralCultureCode = "und";

        /// <summary>Default folder inside BASE.Contents for the platform's own wikis.</summary>
        public const string DefaultMirrorAppRoot = "Wiki";

        /// <summary>Default folder inside BASE.Contents for system-shipped module wikis, kept apart from the platform's own.</summary>
        public const string DefaultMirrorModuleRoot = "ModuleWiki";

        /// <summary>The key of the platform's help wiki.</summary>
        public const string HelpWikiKey = "help";
    }
}
