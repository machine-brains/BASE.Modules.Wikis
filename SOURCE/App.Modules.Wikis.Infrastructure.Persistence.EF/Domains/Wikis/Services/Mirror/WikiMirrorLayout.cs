using App.Modules.Wikis.Domain.Domains.Wikis.Configuration.Implementations;
using App.Modules.Wikis.Domain.Domains.Wikis.Constants;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>
    /// Builds the paths of a system wiki's files in <c>BASE.Contents</c> (ADR-044, plan section 2.4).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: one definition of where each file lives, so the writer, the sweep and the restore cannot disagree.
    /// The layout nests above the record to keep wikis apart (<c>{root}/{subject-id}/{key}[.{culture}]/</c>); each
    /// page is a folder named by its GUID, which is its identity, holding <c>current.yaml</c>, <c>draft.yaml</c> and
    /// <c>media/</c>; wiki-wide media sits in the wiki folder's own <c>media/</c>.
    /// </para>
    /// <para>
    /// Constellation: the root folder comes from configuration (<c>MirrorAppRoot</c>, <c>MirrorModuleRoot</c>) by
    /// subject kind; only the kinds with a root are ever mirrored. Invariants: no folder is ever derived from a page
    /// path (a page's namespace and leaf live inside its <c>current.yaml</c>, so a rename moves no folder); every
    /// path uses forward slashes and is relative to the contents root; the longest possible path stays within the
    /// Windows limit (a wiki key is at most 32 characters and a language code at most 10).
    /// </para>
    /// </remarks>
    public static class WikiMirrorLayout
    {
        /// <summary>The file name of a wiki's own settings.</summary>
        public const string WikiFileName = "wiki.yaml";

        /// <summary>The file name of a page's live text.</summary>
        public const string CurrentFileName = "current.yaml";

        /// <summary>The file name of a page's working copy.</summary>
        public const string DraftFileName = "draft.yaml";

        /// <summary>The folder name that holds media.</summary>
        public const string MediaFolderName = "media";

        /// <summary>The folder name that holds files that failed an identity check.</summary>
        public const string QuarantineFolderName = "_quarantine";

        /// <summary>The extension of a media sidecar file.</summary>
        public const string SidecarExtension = "yaml";

        /// <summary>
        /// Gets the mirror root folder for a subject kind, or null when that kind is never mirrored.
        /// </summary>
        /// <param name="kind">The subject kind.</param>
        /// <param name="configuration">The wiki configuration.</param>
        public static string? RootFor(WikiSubjectKind kind, WikiConfigurationsGroup configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            return kind switch
            {
                WikiSubjectKind.App => Clean(configuration.MirrorAppRoot),
                WikiSubjectKind.Module => Clean(configuration.MirrorModuleRoot),
                _ => null,
            };
        }

        /// <summary>Gets the folder of one wiki.</summary>
        /// <param name="root">The mirror root folder.</param>
        /// <param name="subjectId">The subject id.</param>
        /// <param name="key">The wiki key.</param>
        /// <param name="cultureCode">The wiki language.</param>
        public static string WikiFolder(string root, Guid subjectId, string key, string cultureCode)
        {
            string suffix = string.Equals(cultureCode, WikiDomainConstants.NeutralCultureCode, StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : "." + cultureCode;
            return root + "/" + subjectId.ToString("D") + "/" + key + suffix;
        }

        /// <summary>Gets the path of a wiki's <c>wiki.yaml</c>.</summary>
        /// <param name="wikiFolder">The wiki folder.</param>
        public static string WikiFile(string wikiFolder)
        {
            return wikiFolder + "/" + WikiFileName;
        }

        /// <summary>Gets a page's record folder; its name is the page's identity.</summary>
        /// <param name="wikiFolder">The wiki folder.</param>
        /// <param name="pageId">The page id.</param>
        public static string PageFolder(string wikiFolder, Guid pageId)
        {
            return wikiFolder + "/" + pageId.ToString("D");
        }

        /// <summary>Gets the path of a page's live file.</summary>
        /// <param name="wikiFolder">The wiki folder.</param>
        /// <param name="pageId">The page id.</param>
        public static string CurrentFile(string wikiFolder, Guid pageId)
        {
            return PageFolder(wikiFolder, pageId) + "/" + CurrentFileName;
        }

        /// <summary>Gets the path of a page's draft file.</summary>
        /// <param name="wikiFolder">The wiki folder.</param>
        /// <param name="pageId">The page id.</param>
        public static string DraftFile(string wikiFolder, Guid pageId)
        {
            return PageFolder(wikiFolder, pageId) + "/" + DraftFileName;
        }

        /// <summary>Gets the media folder of an owner: a page folder or a wiki folder.</summary>
        /// <param name="ownerFolder">The page folder or the wiki folder.</param>
        public static string MediaFolder(string ownerFolder)
        {
            return ownerFolder + "/" + MediaFolderName;
        }

        /// <summary>Gets the path of a media file.</summary>
        /// <param name="ownerFolder">The page folder or the wiki folder.</param>
        /// <param name="mediaId">The media id.</param>
        /// <param name="mediaType">The IANA media type, which decides the extension.</param>
        public static string MediaFile(string ownerFolder, Guid mediaId, string mediaType)
        {
            return MediaFolder(ownerFolder) + "/" + mediaId.ToString("D") + "." + MediaExtension(mediaType);
        }

        /// <summary>Gets the path of a media item's sidecar.</summary>
        /// <param name="ownerFolder">The page folder or the wiki folder.</param>
        /// <param name="mediaId">The media id.</param>
        public static string MediaSidecar(string ownerFolder, Guid mediaId)
        {
            return MediaFolder(ownerFolder) + "/" + mediaId.ToString("D") + "." + SidecarExtension;
        }

        /// <summary>Gets the file extension for a media type.</summary>
        /// <param name="mediaType">The IANA media type.</param>
        public static string MediaExtension(string mediaType)
        {
            return (mediaType ?? string.Empty).Trim().ToLowerInvariant() switch
            {
                "image/png" => "png",
                "image/jpeg" => "jpg",
                "image/gif" => "gif",
                "image/webp" => "webp",
                "image/svg+xml" => "svg",
                "application/pdf" => "pdf",
                WikiDomainConstants.DrawioSourceMediaType => "drawio",
                _ => "bin",
            };
        }

        /// <summary>Gets where a file that failed an identity check is moved to.</summary>
        /// <param name="root">The mirror root folder the file was found under.</param>
        /// <param name="originalRelativePath">The file's path relative to the contents root.</param>
        public static string QuarantinePath(string root, string originalRelativePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(originalRelativePath);
            string beneathRoot = originalRelativePath.StartsWith(root + "/", StringComparison.Ordinal)
                ? originalRelativePath[(root.Length + 1)..]
                : originalRelativePath;
            return root + "/" + QuarantineFolderName + "/" + beneathRoot;
        }

        /// <summary>
        /// Gets the length of the longest path the layout can produce beneath a contents root, for the path budget
        /// test.
        /// </summary>
        /// <param name="contentsRootLength">The length of the contents root path, with its trailing separator.</param>
        /// <param name="rootFolder">The mirror root folder.</param>
        public static int LongestPathLength(int contentsRootLength, string rootFolder)
        {
            string key = new string('k', App.Modules.Wikis.Domain.Domains.Wikis.Services.WikiPathRules.MaxKeyLength);
            string culture = new string('c', App.Modules.Wikis.Domain.Domains.Wikis.Services.WikiPathRules.MaxCultureLength);
            string wikiFolder = WikiFolder(rootFolder, Guid.NewGuid(), key, culture);
            string page = PageFolder(wikiFolder, Guid.NewGuid());
            string longest = MediaSidecar(page, Guid.NewGuid());
            return contentsRootLength + longest.Length;
        }

        private static string? Clean(string? folder)
        {
            string trimmed = (folder ?? string.Empty).Trim().Trim('/', '\\');
            return trimmed.Length == 0 ? null : trimmed;
        }
    }
}
