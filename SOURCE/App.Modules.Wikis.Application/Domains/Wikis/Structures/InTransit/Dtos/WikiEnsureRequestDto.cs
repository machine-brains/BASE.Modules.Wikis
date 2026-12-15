using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// A request to make sure a wiki exists for a subject, creating it when the caller is allowed to.
    /// </summary>
    /// <remarks>
    /// Objective: the only way a wiki is created from a request (ADR-044 decision 1). Constellation: handled by
    /// <c>WikiApplicationService.EnsureAsync</c>, which asks the subject's <c>IWikiSubjectAuthority</c>.
    /// Invariant: there is no system-content field: that flag comes from the authority, never the request.
    /// </remarks>
    public class WikiEnsureRequestDto
    {
        /// <summary>The kind of subject that will own the wiki.</summary>
        public WikiSubjectKind SubjectKind { get; set; }

        /// <summary>The owning subject's id.</summary>
        public Guid SubjectId { get; set; }

        /// <summary>The wiki key: lower-case words joined by hyphens, at most 32 characters.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>The wiki language; empty means language-neutral (<c>und</c>).</summary>
        public string CultureCode { get; set; } = string.Empty;

        /// <summary>The title used when the wiki is created.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>The description used when the wiki is created.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>The release mode used when the wiki is created; defaults to <c>Direct</c>.</summary>
        public WikiReleaseMode ReleaseMode { get; set; } = WikiReleaseMode.Direct;
    }
}
