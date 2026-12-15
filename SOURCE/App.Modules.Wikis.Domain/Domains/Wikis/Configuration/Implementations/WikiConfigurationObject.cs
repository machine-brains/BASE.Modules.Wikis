using App.Modules.Wikis;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Sys.Shared.Attributes;
using App.Modules.Sys.Shared.Domains.Configuration.Attributes;
using App.Modules.Sys.Shared.Domains.Configuration.Models;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations
{
    /// <summary>
    /// Administrator-tunable configuration section governing wiki resolution and
    /// rendering behaviour for the Wikis module.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the production replacement for the template example configuration
    /// object. It exposes the behavioural flags that differ legitimately between
    /// deployments (folder index resolution, default document/format names, and
    /// cross-link handling) without introducing magic strings. The bound section
    /// path is <c>App:Domains:Wiki</c>.
    /// </para>
    /// <para>
    /// Inherits from <see cref="IConfigurationsGroup"/> (which in turn carries the
    /// singleton lifecycle), so it is discovered and bound by convention rather
    /// than manual startup wiring.
    /// </para>
    /// </remarks>
    [Alias(WikisConfigKeys.Wikis)]
    [ConfigurationsGroupDescription(
        SectionPath,
        "Wiki Configuration",
        "Configuration governing wiki resolution, rendering, editor behavior, languages, and the two-place save of system wikis.")]
    public class WikiConfigurationsGroup : IConfigurationsGroup
    {
        /// <summary>
        /// Configuration section path for the wiki behaviour settings.
        /// </summary>
        public const string SectionPath = WikisConfigKeys.Wikis;

        /// <summary>
        /// Gets or sets the default name of the index/root document within a
        /// folder. No file extension is stored: the extension is implied by the
        /// content-format parser (e.g. <c>home</c> resolves to <c>home.md</c>
        /// under a markdown parser).
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.DefaultRootDocumentName,
            "Default Root Document Name",
            "The extension-less slug of the index document looked up inside a folder (for example 'home'). The extension is supplied by the content-format parser.",
            WikiDomainConstants.DefaultRootDocumentName)]
        public string DefaultRootDocumentName { get; set; } = WikiDomainConstants.DefaultRootDocumentName;

        /// <summary>
        /// Gets or sets how a folder-style path such as <c>a/b/c</c> is resolved
        /// against a folder index document versus a leaf page.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.FolderIndexResolutionMode,
            "Folder Index Resolution Mode",
            "Whether 'a/b/c' is resolved as the folder index 'a/b/c/{root}' before falling back to the leaf page 'a/b/c', or the reverse, or only one of them.",
            nameof(Enums.FolderIndexResolutionMode.IndexThenPage))]
        public FolderIndexResolutionMode FolderIndexResolutionMode { get; set; } = FolderIndexResolutionMode.IndexThenPage;

        /// <summary>
        /// Gets or sets the default content-format key applied to new page
        /// versions when none is supplied (per the ADR-018E content-format DSL).
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.DefaultContentFormatKey,
            "Default Content Format Key",
            "The content-format key applied to a saved page when none is specified (for example 'markdown').",
            WikiDomainConstants.DefaultContentFormatKey)]
        public string DefaultContentFormatKey { get; set; } = WikiDomainConstants.DefaultContentFormatKey;

        /// <summary>
        /// Gets or sets a value indicating whether <c>wiki:{key}:{slug}</c>
        /// cross-wiki links are resolved across mounted wiki roots.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.EnableCrossWikiLinks,
            "Enable Cross-Wiki Links",
            "When enabled, 'wiki:{key}:{slug}' tokens resolve to pages in other mounted wiki roots; when disabled they are treated as plain text.",
            "true")]
        public bool EnableCrossWikiLinks { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether an unresolved link renders as
        /// a "create this page" affordance (wiki-style red links) rather than
        /// inert text.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.RenderBrokenLinksAsCreateAffordance,
            "Render Broken Links As Create Affordance",
            "When enabled, a link to a non-existent page renders as a create-page affordance (red link) instead of inert text.",
            "true")]
        public bool RenderBrokenLinksAsCreateAffordance { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the draw.io diagram editor is
        /// available for authoring. When disabled, existing diagrams still render
        /// but no editing affordance is offered.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.EnableDrawioEditor,
            "Enable Draw.io Editor",
            "When enabled, authors can create and edit draw.io diagrams; when disabled, existing diagrams still render but no editing affordance is offered.",
            "true")]
        public bool EnableDrawioEditor { get; set; } = true;

        /// <summary>
        /// Gets or sets where the draw.io editor application is sourced from.
        /// <c>Remote</c> loads the editor from a hosted origin (the shipped
        /// default); <c>SelfHosted</c> loads it from an on-premise origin for
        /// deployments that must keep the editor assets local. This is
        /// independent of where diagram content is persisted.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.DrawioEditorSourceMode,
            "Draw.io Editor Source Mode",
            "Where the draw.io editor application is loaded from: 'Remote' (a hosted origin; the default, because the governance concern is local storage of content, not editor source) or 'SelfHosted' (an on-premise origin).",
            WikiDomainConstants.DefaultDrawioEditorSourceMode)]
        public DrawioEditorSourceMode DrawioEditorSourceMode { get; set; } = DrawioEditorSourceMode.Remote;

        /// <summary>
        /// Gets or sets the base URL of the draw.io editor application. Used as
        /// the remote embed origin, or repointed at an in-house deploy when
        /// <see cref="DrawioEditorSourceMode"/> is <c>SelfHosted</c>.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.DrawioEditorBaseUrl,
            "Draw.io Editor Base URL",
            "The base URL of the draw.io editor application (the remote embed origin, or an in-house origin when the source mode is 'SelfHosted').",
            WikiDomainConstants.DefaultDrawioEditorBaseUrl)]
        public string DrawioEditorBaseUrl { get; set; } = WikiDomainConstants.DefaultDrawioEditorBaseUrl;

        /// <summary>
        /// Gets or sets the authoritative (write + read) storage sink for new
        /// page-version bodies (ADR-018N). <c>Database</c> is the shipped default
        /// (transactional and full-text-indexable); <c>ObjectStore</c> keeps
        /// body bytes out of the relational backup; <c>FileSystem</c> writes
        /// bodies to a configured external content repository for the Phase-J
        /// source-tree round-trip. This is independent of where media assets are
        /// stored (media is always object-store blob-backed).
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.MirrorEnabled,
            "Mirror System Wikis To BASE.Contents",
            "When enabled, pages, drafts and media of wikis flagged as system content are also written to BASE.Contents so a wiped database can be rebuilt. Wikis of people, projects and third-party modules are never mirrored. The root folder comes from App:Domains:StructuredContent:ContentsRootPath and must exist; the mirror never creates it. Off by default; on in development.",
            "false")]
        public bool MirrorEnabled { get; set; }

        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.RecoveryImportEnabled,
            "Recover System Wikis From BASE.Contents",
            "When enabled, after every seeder has run, records of system wikis that exist as files in BASE.Contents but are missing from the database are imported. The database always wins; files that fail an identity check are quarantined, never adopted.",
            "false")]
        public bool RecoveryImportEnabled { get; set; }

        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.MirrorAppRoot,
            "Mirror Root Folder For App Wikis",
            "The folder inside BASE.Contents that holds the platform's own wikis.",
            WikiDomainConstants.DefaultMirrorAppRoot)]
        public string MirrorAppRoot { get; set; } = WikiDomainConstants.DefaultMirrorAppRoot;

        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.MirrorModuleRoot,
            "Mirror Root Folder For System-Module Wikis",
            "The folder inside BASE.Contents that holds the wikis of system-shipped modules, kept apart from the platform's own wikis.",
            WikiDomainConstants.DefaultMirrorModuleRoot)]
        public string MirrorModuleRoot { get; set; } = WikiDomainConstants.DefaultMirrorModuleRoot;

        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.DraftMirrorDebounceMilliseconds,
            "Draft Mirror Debounce (Milliseconds)",
            "How long to wait after a draft save before writing its file, so frequent autosaves do not write the disk each time.",
            "2000")]
        public int DraftMirrorDebounceMilliseconds { get; set; } = 2000;

        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.MirrorMaxMediaBytes,
            "Mirror Maximum Media Size (Bytes)",
            "Media larger than this is not copied into BASE.Contents; a visible warning is recorded instead.",
            "5242880")]
        public long MirrorMaxMediaBytes { get; set; } = 5_242_880;

        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.SystemDefaultCultureCode,
            "System Default Wiki Language",
            "The language read when neither the address, the person nor the workspace names one. Never assumed to be English; 'und' means the language-neutral wiki.",
            WikiDomainConstants.NeutralCultureCode)]
        public string SystemDefaultCultureCode { get; set; } = WikiDomainConstants.NeutralCultureCode;

        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.DefaultHostNamespace,
            "Default Host Namespace",
            "The default wiki root namespace key presented to the client when no explicit namespace is configured. Empty string means the client should use the root/default namespace.",
            "")]
        public string DefaultHostNamespace { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the default page slug presented to the client when no
        /// explicit slug is configured in a hosted wiki leaf model. An empty
        /// string instructs the client to substitute the
        /// <see cref="DefaultRootDocumentName"/> value (e.g. <c>home</c>) so
        /// the translation is driven from a single configurable source.
        /// Defaults to <see cref="string.Empty"/>.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.DefaultHostSlug,
            "Default Host Slug",
            "The default page slug presented to the client when no explicit slug is configured. Empty string instructs the client to use the DefaultRootDocumentName (e.g. 'home') as the effective slug.",
            "")]
        public string DefaultHostSlug { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message rendered inside the wiki host control when
        /// the requested page does not yet have any content. This message is
        /// shown only after the server has responded and confirmed there is no
        /// content — it is never shown while the request is still in flight.
        /// </summary>
        [ConfigurationPropertyDescriptionAttribute(
            true,
            true,
            WikisConfigKeys.NoContentMessage,
            "No Content Message",
            """
            # No Content
                    
            Create a new page by selecting *Edit* 
            and developing a page with an H1 title and some content. 
            """)]
        public string NoContentMessage { get; set; } = "# No Content #\n\nCreate a new page by selecting *Edit*\nand developing a page with an H1 title and some content.";
    }
}
