namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>One access grant as written into <c>wiki.yaml</c>, so a restored wiki is not left open or locked.</summary>
    /// <remarks>
    /// Objective: carry a grant with its scope (wiki, namespace prefix or page) through the mirror (ADR-044 D13).
    /// Invariant: exactly one scope applies: <see cref="PageId"/>, or <see cref="PathPrefix"/>, or neither (whole wiki).
    /// </remarks>
    public sealed class WikiMirrorGrant
    {
        /// <summary>The grant's id.</summary>
        public Guid Id { get; set; }

        /// <summary>The permission key.</summary>
        public string PermissionKey { get; set; } = string.Empty;

        /// <summary>The principal type (the shared PrincipalType value).</summary>
        public int PrincipalType { get; set; }

        /// <summary>The principal id.</summary>
        public Guid PrincipalId { get; set; }

        /// <summary>The namespace the grant applies to, or null.</summary>
        public string? PathPrefix { get; set; }

        /// <summary>The page the grant applies to, or null.</summary>
        public Guid? PageId { get; set; }
    }
}
