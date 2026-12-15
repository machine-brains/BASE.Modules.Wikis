using App.Modules.Sys.Interfaces.Controllers.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Services;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Interfaces.API.REST.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace App.Modules.Wikis.Interfaces.API.REST.Domains.V1.Wikis
{
    /// <summary>
    /// REST surface for wiki pages: read-only lists plus the access-checked actions that read, save, publish,
    /// move and restore text.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: there is no general create or update route for pages (ADR-044 decision 5); the CRUD write routes
    /// are not inherited, because they skipped the wiki's own access rules. Every write goes through an action
    /// that <see cref="IWikiPageApplicationService"/> authorises.
    /// </para>
    /// <para>
    /// Constellation: Controller -> <see cref="IWikiPageApplicationService"/>. GetAll is
    /// <see cref="GetByWikiAsync"/>; GetOne is the two content reads; Save is <see cref="SaveContentAsync"/>.
    /// Invariant: the controller only adapts HTTP: a denial is 403, a missing or hidden page 404, an edit conflict
    /// 409.
    /// </para>
    /// </remarks>
    [Route(ApiRoutes.Rest.V1.WikiPages.Base)]
    public class WikiPageController
        : ReadControllerBase<WikiPageReadDto>
    {
        private readonly IWikiPageApplicationService _service;

        /// <summary>Initialises a new instance of the <see cref="WikiPageController"/> class.</summary>
        /// <param name="service">The page application service.</param>
        public WikiPageController(IWikiPageApplicationService service)
            : base(service)
        {
            this._service = service;
        }

        /// <summary>Lists the pages of a wiki the caller may see.</summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpGet(ApiRoutes.Rest.V1.WikiPages.ByWikiAction)]
        [ProducesResponseType(200)]
        public async Task<ActionResult<IReadOnlyList<WikiPageReadDto>>> GetByWikiAsync(
            Guid wikiId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WikiPageReadDto> pages = await this._service
                .GetPagesByWikiAsync(wikiId, cancellationToken)
                .ConfigureAwait(false);
            return this.Ok(pages);
        }

        /// <summary>Reads a page by id.</summary>
        /// <param name="id">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpGet(ApiRoutes.Rest.V1.WikiPages.ContentByIdAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<WikiPageContentReadDto>> GetContentByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            WikiPageContentReadDto? content = await this._service
                .GetContentByIdAsync(id, cancellationToken)
                .ConfigureAwait(false);
            if (content is null)
            {
                return this.NotFound();
            }

            return content;
        }

        /// <summary>Reads a page by wiki and path.</summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="path">The page path.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpGet(ApiRoutes.Rest.V1.WikiPages.ContentByPathAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<WikiPageContentReadDto>> GetContentByPathAsync(
            Guid wikiId,
            string path,
            CancellationToken cancellationToken = default)
        {
            WikiPageContentReadDto? content = await this._service
                .GetContentByPathAsync(wikiId, path, cancellationToken)
                .ConfigureAwait(false);
            if (content is null)
            {
                return this.NotFound();
            }

            return content;
        }

        /// <summary>Saves text at a path: the live page in Direct mode, the draft in Draft mode.</summary>
        /// <param name="request">The save request.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost(ApiRoutes.Rest.V1.WikiPages.SaveContentAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        [ProducesResponseType(409)]
        public Task<ActionResult<WikiPageContentReadDto>> SaveContentAsync(
            [FromBody] WikiPageContentWriteDto request,
            CancellationToken cancellationToken = default)
        {
            return this.GuardedAsync(() => this._service.SaveContentAsync(request, cancellationToken));
        }

        /// <summary>Submits an open draft for review.</summary>
        /// <param name="id">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost(ApiRoutes.Rest.V1.WikiPages.SubmitForReviewAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(403)]
        [ProducesResponseType(409)]
        public Task<ActionResult<WikiPageContentReadDto>> SubmitForReviewAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return this.GuardedAsync(() => this._service.SubmitForReviewAsync(id, cancellationToken));
        }

        /// <summary>Releases the open draft so readers see it.</summary>
        /// <param name="id">The page id.</param>
        /// <param name="force">Release even though the live page changed after the draft began.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost(ApiRoutes.Rest.V1.WikiPages.ReleaseAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(403)]
        [ProducesResponseType(409)]
        public Task<ActionResult<WikiPageContentReadDto>> ReleaseAsync(
            Guid id,
            [FromQuery] bool force = false,
            CancellationToken cancellationToken = default)
        {
            return this.GuardedAsync(() => this._service.ReleaseAsync(id, force, cancellationToken));
        }

        /// <summary>Discards the open draft.</summary>
        /// <param name="id">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost(ApiRoutes.Rest.V1.WikiPages.DiscardDraftAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(403)]
        public Task<ActionResult<WikiPageContentReadDto>> DiscardDraftAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return this.GuardedAsync(() => this._service.DiscardDraftAsync(id, cancellationToken));
        }

        /// <summary>Moves a page and every page beneath it to a new path.</summary>
        /// <param name="request">The move request.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost(ApiRoutes.Rest.V1.WikiPages.MoveAction)]
        [ProducesResponseType(204)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> MoveAsync(
            [FromBody] WikiPageMoveRequestDto request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                bool moved = await this._service.MoveAsync(request, cancellationToken).ConfigureAwait(false);
                return moved ? this.NoContent() : this.NotFound();
            }
            catch (UnauthorizedAccessException exception)
            {
                return this.StatusCode(StatusCodes.Status403Forbidden, exception.Message);
            }
            catch (ArgumentException exception)
            {
                return this.BadRequest(exception.Message);
            }
        }

        /// <summary>Lists a page's earlier states, newest first.</summary>
        /// <param name="id">The page id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpGet(ApiRoutes.Rest.V1.WikiPages.HistoryAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<IReadOnlyList<WikiPageHistoryEntryDto>>> GetHistoryAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WikiPageHistoryEntryDto>? history = await this._service
                .GetHistoryAsync(id, cancellationToken)
                .ConfigureAwait(false);
            if (history is null)
            {
                return this.NotFound();
            }

            return this.Ok(history);
        }

        /// <summary>Saves an earlier state's text as a new current state.</summary>
        /// <param name="id">The page id.</param>
        /// <param name="validFromUtc">The <c>ValidFromUtc</c> of the history entry to restore.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost(ApiRoutes.Rest.V1.WikiPages.RestoreAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<WikiPageContentReadDto>> RestoreFromHistoryAsync(
            Guid id,
            [FromQuery] DateTime validFromUtc,
            CancellationToken cancellationToken = default)
        {
            WikiPageContentReadDto? restored = await this._service
                .RestoreFromHistoryAsync(id, validFromUtc, cancellationToken)
                .ConfigureAwait(false);
            if (restored is null)
            {
                return this.NotFound();
            }

            return restored;
        }

        private async Task<ActionResult<WikiPageContentReadDto>> GuardedAsync(Func<Task<WikiPageContentReadDto>> action)
        {
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException exception)
            {
                return this.StatusCode(StatusCodes.Status403Forbidden, exception.Message);
            }
            catch (WikiEditConflictException exception)
            {
                return this.Conflict(exception.Message);
            }
            catch (ArgumentException exception)
            {
                return this.BadRequest(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                return this.Conflict(exception.Message);
            }
        }
    }
}
