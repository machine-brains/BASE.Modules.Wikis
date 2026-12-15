using App.Modules.Sys.Interfaces.Controllers.Base;
using App.Modules.Sys.Shared.Domains.Presentation.Constants;
using App.Modules.Sys.Shared.Domains.Presentation.Controllers;
using App.Modules.Wikis.Application.Domains.Wikis.Services;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Interfaces.API.REST.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace App.Modules.Wikis.Interfaces.API.REST.Domains.V1.Wikis
{
    /// <summary>
    /// REST surface for wiki access grants: no unrestricted reads, and every write demands the right to administer
    /// access at the grant's scope.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: grants are authorisation rows, and the BASE security rule is never to hand out raw authorisation
    /// data. The inherited CRUD list and get routes would return every grant a caller is allowed to see by share,
    /// so this controller does not derive from the CRUD base. It offers one read, the grants of a wiki for someone who
    /// administers it, and the write routes of the base by hand.
    /// </para>
    /// <para>
    /// Constellation: Controller -> <see cref="IWikiAclApplicationService"/>, which checks <c>AdministerAccess</c> on the
    /// wiki, namespace or page of each grant. A denial is 403 and an unknown grant looks like a denial. Invariant: the
    /// controller adapts HTTP only.
    /// </para>
    /// </remarks>
    [ApiController]
    [Route(ApiRoutes.Rest.V1.WikiAcls.Base)]
    public class WikiAclController : BASEControllerBase, IHasScopedController
    {
        private readonly IWikiAclApplicationService _service;

        /// <summary>Initialises a new instance of the <see cref="WikiAclController"/> class.</summary>
        /// <param name="service">The grant application service.</param>
        public WikiAclController(IWikiAclApplicationService service)
        {
            this._service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <summary>Lists the grants of a wiki for someone who may administer access to it.</summary>
        /// <param name="wikiId">The wiki id.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpGet(ApiRoutes.Rest.V1.WikiAcls.ByWikiAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(403)]
        public async Task<ActionResult<IReadOnlyList<WikiAclReadDto>>> GetByWikiAsync(
            Guid wikiId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WikiAclReadDto>? grants = await this._service.GetForWikiAsync(wikiId, cancellationToken).ConfigureAwait(false);
            if (grants is null)
            {
                return this.StatusCode(StatusCodes.Status403Forbidden, "The current principal is not permitted to administer access here.");
            }

            return this.Ok(grants);
        }

        /// <summary>Creates a grant.</summary>
        /// <param name="dto">The grant.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        public Task<ActionResult<WikiAclReadDto>> CreateAsync(
            [FromBody] WikiAclWriteDto dto,
            CancellationToken cancellationToken = default)
        {
            return this.GuardedAsync(() => this._service.CreateAsync(dto, cancellationToken));
        }

        /// <summary>Updates a grant.</summary>
        /// <param name="id">The grant id.</param>
        /// <param name="dto">The grant.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPut(ApiConstants.StandardRoutes.Update)]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        public Task<ActionResult<WikiAclReadDto>> UpdateAsync(
            Guid id,
            [FromBody] WikiAclWriteDto dto,
            CancellationToken cancellationToken = default)
        {
            return this.GuardedAsync(() => this._service.UpdateAsync(id, dto, cancellationToken));
        }

        /// <summary>Changes a grant's record state (for example to retire it).</summary>
        /// <param name="id">The grant id.</param>
        /// <param name="request">The requested record state.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPatch(ApiConstants.StandardRoutes.RecordState)]
        [ProducesResponseType(204)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        public async Task<IActionResult> TransitionRecordStateAsync(
            Guid id,
            [FromBody] RecordStateTransitionRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (string.IsNullOrWhiteSpace(request.RecordState))
            {
                return this.BadRequest("RecordState cannot be null or empty.");
            }

            try
            {
                await this._service.TransitionRecordStateAsync(id, request.RecordState, cancellationToken).ConfigureAwait(false);
                return this.NoContent();
            }
            catch (UnauthorizedAccessException exception)
            {
                return this.StatusCode(StatusCodes.Status403Forbidden, exception.Message);
            }
        }

        private async Task<ActionResult<WikiAclReadDto>> GuardedAsync(Func<Task<WikiAclReadDto>> action)
        {
            try
            {
                return this.Ok(await action().ConfigureAwait(false));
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
    }
}
