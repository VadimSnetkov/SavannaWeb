using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Savanna.Contracts;
using Savanna.SavedGames.Api.Service;
using Savanna.ServiceDefaults.Extensions;

namespace Savanna.SavedGames.Api.Controllers;

[ApiController]
[Route("api/saves")]
[Authorize(Policy = "Player")]
public sealed class SavesController : ControllerBase
{
    private readonly SavedGameService _saves;
    private readonly SimulationClient _simulation;
    private readonly IValidator<SaveGameRequest> _validator;
    private readonly ILogger<SavesController> _logger;

    /// Summary:
    /// Connects owned persistence to the simulation API without referencing engine code.
    public SavesController(SavedGameService saves, SimulationClient simulation, IValidator<SaveGameRequest> validator,
        ILogger<SavesController> logger)
    { _saves = saves; _simulation = simulation; _validator = validator; _logger = logger; }

    /// Summary:
    /// Returns the caller's saves with round and per-species living counts.
    [HttpGet]
    public async Task<ActionResult<SavedGameSummary[]>> List(CancellationToken cancellationToken) =>
        Ok(await _saves.List(User.PlayerId(), cancellationToken));

    /// Summary:
    /// Fetches a paused, owned checkpoint directly from simulation and persists it.
    [HttpPost]
    public async Task<IActionResult> Save(SaveGameRequest request, CancellationToken cancellationToken)
    {
        var validation = _validator.Validate(request);
        if (!validation.IsValid) return UnprocessableEntity(new ValidationProblemDetails(validation.ToDictionary()) { Status = 422 });
        return await WithSimulation(async () =>
        {
            using var response = await _simulation.Send(Request.Headers.Authorization.ToString(), HttpMethod.Get,
                $"api/games/{request.GameId}/checkpoint", null, cancellationToken);
            if (!response.IsSuccessStatusCode) return await Forward(response, cancellationToken);
            var checkpoint = await response.Content.ReadFromJsonAsync<GameCheckpoint>(cancellationToken)
                ?? throw new InvalidOperationException("Simulation returned an empty checkpoint.");
            return Ok(await _saves.Save(User.PlayerId(), request.Name, checkpoint, cancellationToken));
        }, cancellationToken);
    }

    /// Summary:
    /// Loads an owned save into a new paused simulation session.
    [HttpPost("{id:guid}/load")]
    public async Task<IActionResult> Load(Guid id, CancellationToken cancellationToken)
    {
        var checkpoint = await _saves.Read(User.PlayerId(), id, cancellationToken);
        if (checkpoint is null) return NotFound(new ProblemDetails { Status = 404, Title = "Saved game not found." });
        return await WithSimulation(async () =>
        {
            using var response = await _simulation.Send(Request.Headers.Authorization.ToString(), HttpMethod.Post,
                "api/games/import", checkpoint, cancellationToken);
            return await Forward(response, cancellationToken);
        }, cancellationToken);
    }

    /// Summary:
    /// Removes an owned save and leaves the active simulation unchanged.
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (await _saves.Delete(User.PlayerId(), id, cancellationToken) == 0)
            return NotFound(new ProblemDetails { Status = 404, Title = "Saved game not found." });
        return NoContent();
    }

    /// Summary:
    /// Preserves the simulation API's HTTP status and JSON response.
    private static async Task<ContentResult> Forward(HttpResponseMessage response, CancellationToken cancellationToken) => new()
    {
        StatusCode = (int)response.StatusCode, ContentType = "application/json",
        Content = await response.Content.ReadAsStringAsync(cancellationToken)
    };

    /// Summary:
    /// Reports temporary simulation outages without claiming that a save succeeded.
    private async Task<IActionResult> WithSimulation(Func<Task<IActionResult>> operation, CancellationToken cancellationToken)
    {
        try { return await operation(); }
        catch (Exception exception) when (exception is HttpRequestException ||
            exception is TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Simulation API is unavailable.");
            return StatusCode(503, new ProblemDetails { Status = 503, Title = "Simulation is unavailable. Try again shortly." });
        }
    }
}
