using JobAgent.Api.Extensions;
using JobAgent.Application.Common.Results;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace JobAgent.Api.Controllers;

[ApiController]
public abstract class BaseController(ISender sender) : ControllerBase
{
    protected ISender Sender { get; } = sender;

    protected IActionResult OkResult<T>(Result<T> result) =>
        result.IsSuccess
            ? Ok(result)
            : ProblemResult(result);

    protected IActionResult CreatedResult<T>(
        Result<T> result,
        string actionName,
        object routeValues) =>
        result.IsSuccess
            ? CreatedAtAction(actionName, routeValues, result)
            : ProblemResult(result);

    private IActionResult ProblemResult(Result result)
    {
        var problem = result.MapToProblemDetails();

        return StatusCode(
            problem.Status ?? StatusCodes.Status500InternalServerError,
            problem);
    }
}
