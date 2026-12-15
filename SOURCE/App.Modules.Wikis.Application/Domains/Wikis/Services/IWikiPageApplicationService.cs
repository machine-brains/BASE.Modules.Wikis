using App.Modules.Sys.Shared.Domains.Application;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;

namespace App.Modules.Wikis.Application.Domains.Wikis.Services
{
    /// <summary>
    /// Application service for wiki pages: reading, saving, publishing, moving and history.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the one write path for wiki text, so every rule (access, release mode, draft, conflict, hash,
    /// mirror state) is applied in one place (ADR-044). The general CRUD read surface is inherited; there is no
    /// general write route.
    /// </para>
    /// <para>
    /// Constellation: GetAll is <see cref="GetPagesByWikiAsync"/>; GetOne is <see cref="GetContentByIdAsync"/> and
    /// <see cref="GetContentByPathAsync"/>; Save is <see cref="SaveContentAsync"/>. Publishing is
    /// <see cref="SubmitForReviewAsync"/>, <see cref="ReleaseAsync"/> and <see cref="DiscardDraftAsync"/>;
    /// history is <see cref="GetHistoryAsync"/> and <see cref="RestoreFromHistoryAsync"/>. Invariant: a reader
    /// sees only Released text, and a missing, unreleased or forbidden page looks the same to a reader.
    /// </para>
    /// </remarks>
    public interface IWikiPageApplicationService
        : ICrudStateAppService<WikiPageReadDto, WikiPageWriteDto, WikiPageWriteDto>
    {
        /// <summary>Reads a page by id, or null when it is missing or the caller may not read it.</summary>
        /// <param name="id">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiPageContentReadDto?> GetContentByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads a page by wiki and path. A path with no page yet returns an empty projection that tells the
        /// caller whether they may create it; null means the wiki itself is not readable.
        /// </summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="path">The page path.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiPageContentReadDto?> GetContentByPathAsync(Guid wikiId, string path, CancellationToken cancellationToken = default);

        /// <summary>Lists the pages of a wiki the caller may see (readers: Released only).</summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<WikiPageReadDto>> GetPagesByWikiAsync(Guid wikiId, CancellationToken cancellationToken = default);

        /// <summary>Saves text at a path: the live page in Direct mode, the draft in Draft mode.</summary>
        /// <param name="request">The save request.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="UnauthorizedAccessException">The caller may not author here.</exception>
        /// <exception cref="WikiEditConflictException">The live page changed since the editor loaded it.</exception>
        Task<WikiPageContentReadDto> SaveContentAsync(WikiPageContentWriteDto request, CancellationToken cancellationToken = default);

        /// <summary>Submits an open draft for review in a wiki that requires review.</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiPageContentReadDto> SubmitForReviewAsync(Guid pageId, CancellationToken cancellationToken = default);

        /// <summary>Releases the open draft: its text becomes the live page and the draft is closed.</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="force">Release even though the live page changed after the draft began.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="WikiEditConflictException">The live page changed after the draft began and force is false.</exception>
        Task<WikiPageContentReadDto> ReleaseAsync(Guid pageId, bool force, CancellationToken cancellationToken = default);

        /// <summary>Discards the open draft without releasing it.</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiPageContentReadDto> DiscardDraftAsync(Guid pageId, CancellationToken cancellationToken = default);

        /// <summary>Moves a page and every page beneath it; false when the source is missing or the target is taken.</summary>
        /// <param name="request">The move request.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<bool> MoveAsync(WikiPageMoveRequestDto request, CancellationToken cancellationToken = default);

        /// <summary>Lists a page's earlier states, newest first (authors only; null when not permitted).</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<WikiPageHistoryEntryDto>?> GetHistoryAsync(Guid pageId, CancellationToken cancellationToken = default);

        /// <summary>Saves an earlier state's text as a new current state (live in Direct mode, draft otherwise).</summary>
        /// <param name="pageId">The page id.</param>
        /// <param name="validFromUtc">The <c>ValidFromUtc</c> of the history entry to restore.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<WikiPageContentReadDto?> RestoreFromHistoryAsync(Guid pageId, DateTime validFromUtc, CancellationToken cancellationToken = default);
    }
}
