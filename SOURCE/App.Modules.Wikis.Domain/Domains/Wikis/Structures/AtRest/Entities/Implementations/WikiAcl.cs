using App.Modules.Sys.Shared.Domains.Access.Declarations;
using App.Modules.Sys.Shared.Domains.Persistence.Models;
using App.Modules.Sys.Shared.Domains.Persistence.Models.Implementations.Base;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Entities.Implementations
{
    /// <summary>
    /// An access-control entry binding a principal to a permission on a wiki scope, following the framework's
    /// share-based access pattern (a <c>TenantId</c>-per-row model is an explicit anti-pattern here).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: namespaces are logical folders (DokuWiki-style): a page's <c>Path</c> prefix is its namespace,
    /// and permissions attach to namespaces (ADR-018 section 2.4, ADR-WIKI-PATH-BASED-ADDRESSING section 9). A grant
    /// has exactly one of three scopes: a whole wiki (<see cref="WikiFK"/> only), a namespace within a wiki
    /// (<see cref="WikiFK"/> with <see cref="PathPrefix"/>: the page at that path and everything beneath it), or one
    /// page (<see cref="WikiPageFK"/>).
    /// </para>
    /// <para>
    /// Constellation: <c>WikiAccessAuthorizationService</c> resolves a request for a page or a path by the most
    /// specific scope that has any grant for the permission (page, then the longest matching namespace, then the
    /// wiki); the caller must match a grant at that scope. So a grant to one group on a namespace restricts that
    /// namespace to the group, which is how DokuWiki restricts a folder. The principal pair identifies who the grant
    /// is for (User, Group, Workspace, Anonymous or Everyone).
    /// </para>
    /// <para>
    /// Invariant: no grant at any applicable scope means no access. Every resolver applies the reader's grants and
    /// must never act as an existence or content oracle for content the reader cannot see.
    /// </para>
    /// </remarks>
    public class WikiAcl : DefaultEntityBase, IAggregatePart<Wiki>, IAggregatePart<WikiPage>
    {
        /// <summary>
        /// FK to the <see cref="Wiki"/> root this grant applies to, when the
        /// grant is wiki-wide or namespace-scoped. <c>null</c> when the grant is page-scoped.
        /// </summary>
        public Guid? WikiFK { get; set; }

        /// <summary>
        /// The namespace (path prefix) this grant applies to within <see cref="WikiFK"/>: the page at exactly this
        /// path and every page beneath it. <c>null</c> for a whole-wiki or page-scoped grant. Stored normalised,
        /// without leading or trailing separators.
        /// </summary>
        public string? PathPrefix { get; set; }

        /// <summary>
        /// FK to the <see cref="WikiPage"/> this grant applies to, when the
        /// grant is page-scoped. <c>null</c> when the grant is wiki-wide.
        /// </summary>
        public Guid? WikiPageFK { get; set; }

        /// <summary>
        /// The identifier of the principal the grant is issued to. Interpreted
        /// together with <see cref="PrincipalType"/>.
        /// </summary>
        [PersonLink(PersonLinkFate.Kept, "Held by whoever this record now stands for.", OnMerge = PersonLinkOnMerge.Move)]
        public Guid PrincipalId { get; set; }

        /// <summary>
        /// The kind of principal (User, Group, Workspace, or Everyone), stored
        /// as the integer of the shared <c>PrincipalType</c> contract to avoid a
        /// hard enum dependency leaking into this Shared model.
        /// </summary>
        public int PrincipalType { get; set; }

        /// <summary>
        /// The permission key granted, e.g. <c>Wiki:Read</c> or
        /// <c>WikiPage:Write</c>, composed from permission constants rather than
        /// a magic string at the call site.
        /// </summary>
        public string PermissionKey { get; set; } = string.Empty;

        /// <summary>
        /// Navigation: the wiki root, when this grant is wiki-scoped.
        /// </summary>
        public Wiki? Wiki { get; set; }

        /// <summary>
        /// Navigation: the page, when this grant is page-scoped.
        /// </summary>
        public WikiPage? Page { get; set; }
    }
}
