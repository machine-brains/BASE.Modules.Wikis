using App.Modules.Sys.Shared.Domains.AccessControl.Constants;
using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Shared.Domains.Persistence.Models.Implementations.Base;
using App.Modules.Sys.Substrate.Domains.Models;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations
{
    /// <summary>
    /// A <c>Wiki</c> is one wiki owned by one subject (a person, a project, the App or a module), in one language.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: let a subject own many wikis and let the same wiki exist in several languages (ADR-044
    /// decisions 1 and 4). The address of a wiki is (<see cref="SubjectKind"/>, <see cref="SubjectId"/>,
    /// <see cref="Key"/>, <see cref="CultureCode"/>); <see cref="Key"/> is no longer globally unique. A page's own
    /// address stays its <c>Path</c> within the wiki (ADR-WIKI-PATH-BASED-ADDRESSING): a path segment is never
    /// looked up as a wiki.
    /// </para>
    /// <para>
    /// Constellation: <see cref="WikiPage"/> rows belong to a wiki; <see cref="WikiAcl"/> grants are scoped to it;
    /// <c>IWikiSubjectAuthority</c> answers who may create it. Wikis of the same subject and key in different
    /// languages form a family that uses the same page paths. Ownership is a plain id with no foreign key because
    /// the owning aggregates live in other modules.
    /// </para>
    /// <para>
    /// Invariants: <see cref="Key"/>, <see cref="SubjectKind"/>, <see cref="SubjectId"/> and
    /// <see cref="CultureCode"/> never change after creation, so the folders above a record in the mirror never
    /// move. <see cref="IsSystemContent"/> is set only by system code (the platform seeder or the loader of a
    /// system-shipped bundle), never from a request or a document, and is the only thing that makes a wiki
    /// eligible for the two-place save to <c>BASE.Contents</c>.
    /// </para>
    /// </remarks>
    [ClassifiedByDefault(ClassificationLevelKeys.Confidential, "A business record; its creator and the cleared read it.")]
    public class Wiki : DefaultAggregateRootBase, IHasKey, IHasTitleAndDescription, IHasEnabled
    {
        /// <summary>The kind of subject that owns this wiki.</summary>
        public WikiSubjectKind SubjectKind { get; set; } = WikiSubjectKind.App;

        /// <summary>
        /// The owning subject's id (a plain aggregate id, no foreign key; the owner lives in another module).
        /// </summary>
        public Guid SubjectId { get; set; }

        /// <summary>
        /// The language of this wiki as a BCP-47 tag, or <c>und</c> for a language-neutral wiki.
        /// </summary>
        public string CultureCode { get; set; } = Constants.WikiDomainConstants.NeutralCultureCode;

        /// <summary>
        /// The short key of this wiki within its subject: lower-case words joined by hyphens, at most 32
        /// characters (the mirror's path budget depends on that limit).
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Title { get; set; } = string.Empty;

        /// <inheritdoc />
        public string Description { get; set; } = string.Empty;

        /// <inheritdoc />
        public bool Enabled { get; set; }

        /// <summary>Whether a save releases at once (<see cref="WikiReleaseMode.Direct"/>) or saves a draft.</summary>
        public WikiReleaseMode ReleaseMode { get; set; } = WikiReleaseMode.Direct;

        /// <summary>
        /// When true a draft must pass through <c>ForReview</c> before it can be released. Default false.
        /// </summary>
        public bool RequiresReview { get; set; }

        /// <summary>
        /// True only for the platform's own wikis and the wikis of system-shipped modules. Only these are saved
        /// in two places (database and <c>BASE.Contents</c>). Immutable; set by system code only.
        /// </summary>
        public bool IsSystemContent { get; set; }

        /// <summary>Navigation: the pages that belong to this wiki.</summary>
        public ICollection<WikiPage> Pages { get; set; } = new List<WikiPage>();

        /// <summary>Navigation: wiki-wide access-control grants scoped to this wiki.</summary>
        public ICollection<WikiAcl> Acls { get; set; } = new List<WikiAcl>();

        /// <summary>Navigation: media shared by every page of this wiki.</summary>
        public ICollection<WikiMedia> Media { get; set; } = new List<WikiMedia>();
    }
}
