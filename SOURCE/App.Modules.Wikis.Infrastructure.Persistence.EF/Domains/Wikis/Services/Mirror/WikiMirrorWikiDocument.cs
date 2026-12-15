namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>The content of a wiki's <c>wiki.yaml</c>: its identity, settings and access grants.</summary>
    /// <remarks>
    /// Objective: let a restore recreate a wiki, and its access, without any other source. Constellation: written by
    /// <see cref="WikiMirrorCodec.WriteWiki"/> and read by the recovery import. Invariant: <see cref="Id"/> is the wiki's
    /// identity; the folders above the file only separate wikis and must agree with these values.
    /// </remarks>
    public sealed class WikiMirrorWikiDocument
    {
        /// <summary>The wiki id.</summary>
        public Guid Id { get; set; }

        /// <summary>The subject kind name (<c>App</c> or <c>Module</c>).</summary>
        public string SubjectKind { get; set; } = string.Empty;

        /// <summary>The owning subject's id.</summary>
        public Guid SubjectId { get; set; }

        /// <summary>The wiki key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>The wiki language.</summary>
        public string CultureCode { get; set; } = string.Empty;

        /// <summary>The wiki title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The wiki description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Whether the wiki is enabled.</summary>
        public bool Enabled { get; set; }

        /// <summary>The release mode name (<c>Direct</c> or <c>Draft</c>).</summary>
        public string ReleaseMode { get; set; } = string.Empty;

        /// <summary>Whether a draft must pass review.</summary>
        public bool RequiresReview { get; set; }

        /// <summary>The access grants of the wiki, including its namespaces and pages.</summary>
        public List<WikiMirrorGrant> Grants { get; set; } = new List<WikiMirrorGrant>();
    }
}
