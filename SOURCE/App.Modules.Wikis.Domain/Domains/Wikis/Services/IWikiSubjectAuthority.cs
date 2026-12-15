using App.Modules.Sys.Shared.Domains.Application;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// Says who may create and administer the wikis of one kind of subject.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the Wikis module owns wikis but not the things that own them (people, projects, the App,
    /// modules live in other modules), so ownership questions go through one small contract per kind (ADR-044
    /// decision 1). Several implementations selected by kind means a registry, not a direct call.
    /// </para>
    /// <para>
    /// Constellation: <see cref="IWikiSubjectAuthorityRegistry"/> supplies the implementation of a kind. The
    /// Principal and App implementations live in the Wikis application layer; the Project and Module ones live in
    /// their own modules and reach this contract through the Wikis domain assembly. Invariant: an unknown subject
    /// or a denied caller yields false, never an exception that reveals the subject's existence.
    /// </para>
    /// </remarks>
    public interface IWikiSubjectAuthority : IHasApplicationScopeService
    {
        /// <summary>Gets the subject kind this authority serves.</summary>
        WikiSubjectKind Kind { get; }

        /// <summary>Whether the current caller may create a wiki for the subject.</summary>
        /// <param name="subjectId">The subject's id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<bool> CanCreateWikiAsync(Guid subjectId, CancellationToken cancellationToken = default);

        /// <summary>Whether the current caller may administer (configure, grant access to) the subject's wikis.</summary>
        /// <param name="subjectId">The subject's id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<bool> CanAdministerWikisAsync(Guid subjectId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Whether wikis of this subject are the platform's own system content, and so are saved in two places.
        /// The answer comes from system code, never from a request (ADR-044 decision 5).
        /// </summary>
        /// <param name="subjectId">The subject's id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<bool> IsSystemContentAsync(Guid subjectId, CancellationToken cancellationToken = default);
    }

    /// <summary>Supplies the <see cref="IWikiSubjectAuthority"/> of each subject kind.</summary>
    /// <remarks>Built once from the discovered authorities, so no caller filters an enumerable by hand.</remarks>
    public interface IWikiSubjectAuthorityRegistry : IHasApplicationScopeService
    {
        /// <summary>Gets the authority of a kind, or null when none is registered.</summary>
        /// <param name="kind">The subject kind.</param>
        IWikiSubjectAuthority? For(WikiSubjectKind kind);
    }
}
