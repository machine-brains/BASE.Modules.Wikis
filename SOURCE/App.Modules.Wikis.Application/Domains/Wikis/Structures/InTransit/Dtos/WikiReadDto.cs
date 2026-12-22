using App.Modules.Sys.Substrate.Domains.Records.Models;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos
{
    /// <summary>
    /// A wiki as read by a client: its editable fields plus who owns it, its language and how saves publish.
    /// </summary>
    /// <remarks>
    /// Objective: let a client list the wikis a person may read, bind a control to one, and know its release
    /// mode. Constellation: <c>WikiClientRootReadDto</c> adds the caller's authoring flag. Invariant: read-only;
    /// the owner and language are never writable through a DTO.
    /// </remarks>
    public class WikiReadDto : WikiWriteDto, IAggregateRootDto
    {
        /// <summary>The kind of subject that owns the wiki.</summary>
        public WikiSubjectKind SubjectKind { get; set; }

        /// <summary>The owning subject's id.</summary>
        public Guid SubjectId { get; set; }

        /// <summary>The wiki's language, or <c>und</c> for a language-neutral wiki.</summary>
        public string CultureCode { get; set; } = string.Empty;

        /// <summary>Whether a save releases at once or saves a draft.</summary>
        public WikiReleaseMode ReleaseMode { get; set; }

        /// <summary>Whether a draft must pass review before release.</summary>
        public bool RequiresReview { get; set; }

        /// <summary>Whether the wiki is system content (saved in two places).</summary>
        public bool IsSystemContent { get; set; }
    }
}
