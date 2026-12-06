using ApiAggregator.Api.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ApiAggregator.Api.Controllers;

[ApiController]
[Route("api/statistics")]
//[Authorize]
[Produces("application/json")]
public sealed class StatisticsController :ControllerBase
{
    private readonly IApiStatisticsStore _store;
    public StatisticsController(IApiStatisticsStore store)
    {
        this._store = store;
    }

    /// <summary>Per external API: total requests, average response time, and
    /// the same split into fast / average / slow buckets.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ApiStatistics>>
    (StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<IReadOnlyList<ApiStatistics>> Get() 
    {
        return Ok(_store.GetAll());
    }
}