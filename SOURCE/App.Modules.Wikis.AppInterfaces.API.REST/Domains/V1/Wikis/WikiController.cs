using App.Modules.Sys.Interfaces.Controllers.Base;
using App.Modules.Wikis.Application.Domains.Wikis.Services;
using App.Modules.Wikis.Application.Domains.Wikis.Structures.InTransit.Dtos;
using App.Modules.Wikis.Domain.Domains.Wikis.Enums;
using App.Modules.Wikis.Interfaces.API.REST.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace App.Modules.Wikis.Interfaces.API.REST.Domains.V1.Wikis
{
    /// <summary>
    /// REST surface for wikis: read-only lists, language resolution and the one creation action.
    /// </summary>
    /// <remarks>
    /// Objective: expose wikis without a general write route (ADR-044 decision 5). A wiki's owner, language and
    /// system-content flag cannot be set through a generic create or update, so the create and update routes of
    /// the CRUD base are not inherited; <see cref="EnsureAsync"/> is the only way a wiki is created and it asks the
    /// subject's authority. Constellation: Controller -> <see cref="IWikiApplicationService"/>. Invariant: the
    /// controller adapts HTTP only; every rule lives in the application service.
    /// </remarks>
    [Route(ApiRoutes.Rest.V1.Wikis.Base)]
    public class WikiController
        : ReadControllerBase<WikiReadDto>
    {
        private readonly IWikiApplicationService _wikiApplicationService;

        /// <summary>Initialises a new instance of the <see cref="WikiController"/> class.</summary>
        /// <param name="service">The wiki application service.</param>
        public WikiController(IWikiApplicationService service)
            : base(service)
        {
            this._wikiApplicationService = service;
        }

        /// <summary>Gets the client-facing wiki configuration.</summary>
        [HttpGet(ApiRoutes.Rest.V1.Wikis.ClientConfigAction)]
        public ActionResult<WikiClientConfigReadDto> GetClientConfig()
        {
            return this.Ok(this._wikiApplicationService.GetClientConfig());
        }

        /// <summary>Lists the enabled wikis the caller may read, with the caller's rights.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpGet(ApiRoutes.Rest.V1.Wikis.ClientRootsAction)]
        [ProducesResponseType(200)]
        public async Task<ActionResult<IReadOnlyList<WikiClientRootReadDto>>> GetClientRootsAsync(
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WikiClientRootReadDto> roots = await this._wikiApplicationService
                .GetClientRootsAsync(cancellationToken)
                .ConfigureAwait(false);
            return this.Ok(roots);
        }

        /// <summary>Finds the wiki of a subject and key in the language the caller should read.</summary>
        /// <param name="subjectKind">The subject kind.</param>
        /// <param name="subjectId">The subject id.</param>
        /// <param name="key">The wiki key.</param>
        /// <param name="culture">The language asked for, if any.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpGet(ApiRoutes.Rest.V1.Wikis.ResolveAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<WikiClientRootReadDto>> ResolveAsync(
            [FromQuery] WikiSubjectKind subjectKind,
            [FromQuery] Guid subjectId,
            [FromQuery] string key,
            [FromQuery] string? culture = null,
            CancellationToken cancellationToken = default)
        {
            WikiClientRootReadDto? wiki = await this._wikiApplicationService
                .ResolveAsync(subjectKind, subjectId, key, culture, cancellationToken)
                .ConfigureAwait(false);
            if (wiki is null)
            {
                return this.NotFound();
            }

            return wiki;
        }

        /// <summary>Makes sure a wiki exists for a subject, creating it when the subject's authority allows.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        [HttpPost(ApiRoutes.Rest.V1.Wikis.EnsureAction)]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        public async Task<ActionResult<WikiClientRootReadDto>> EnsureAsync(
            [FromBody] WikiEnsureRequestDto request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await this._wikiApplicationService.EnsureAsync(request, cancellationToken).ConfigureAwait(false);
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
