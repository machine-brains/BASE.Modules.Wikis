using App.Modules.Sys.Shared.Domains.Application;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services
{
    /// <summary>
    /// Application service for wikis: the ones a person may read, language resolution, and creation per subject.
    /// </summary>
    /// <remarks>
    /// Objective: a wiki belongs to a subject and a subject may own many (ADR-044). Constellation: GetAll is
    /// <see cref="GetClientRootsAsync"/>; GetOne by subject is <see cref="ResolveAsync"/>; the only creation path
    /// is <see cref="EnsureAsync"/>. Invariant: a request never sets the system-content flag; a wiki the caller may
    /// not read is not listed and not resolvable.
    /// </remarks>
    public interface IWikiApplicationService
        : ICrudStateAppService<WikiReadDto, WikiWriteDto, WikiWriteDto>
    {
        /// <summary>Lists the enabled wikis the caller may read, with the caller's rights.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<WikiClientRootReadDto>> GetClientRootsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Finds the wiki of a subject and key in the language the caller should read, or null when the caller may
        /// read none of the family.
        /// </summary>
        /// <param name="subjectKind">The subject kind.</param>
        /// <param name="subjectId">The subject id.</param>
        /// <param name="key">The wiki key.</param>
        /// <param name="requestedCultureCode">The language asked for in the address, if any.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiClientRootReadDto?> ResolveAsync(
            WikiSubjectKind subjectKind,
            Guid subjectId,
            string key,
            string? requestedCultureCode,
            CancellationToken cancellationToken = default);

        /// <summary>Makes sure a wiki exists for a subject, creating it when the subject's authority allows.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="UnauthorizedAccessException">The caller may not create a wiki for this subject.</exception>
        Task<WikiClientRootReadDto> EnsureAsync(WikiEnsureRequestDto request, CancellationToken cancellationToken = default);

        /// <summary>Gets the client-facing wiki configuration.</summary>
        WikiClientConfigReadDto GetClientConfig();
    }
}
