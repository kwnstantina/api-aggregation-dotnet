using ApiAggregator.Api.Models;
using ApiAggregator.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiAggregator.Api.Controllers
{
    [ApiController]
    [Route("api/aggregation")]
    //[Authorize]
    [Produces("application/json")]
    public class AggregationController : ControllerBase
    {
        private readonly IAggregationService _aggregationService;

        public AggregationController(IAggregationService aggregationService)
        {
            _aggregationService = aggregationService;
        }

        /// <summary>Returns items from all external APIs in one list, filtered and sorted.</summary>
        [HttpGet]
        [ProducesResponseType<AggregationResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AggregationResponse>> Get([FromQuery] AggregationQuery request,
        CancellationToken cancellationToken) 
        {
            return Ok(await _aggregationService.AggregateAsync(request,cancellationToken));
        }
    }
}