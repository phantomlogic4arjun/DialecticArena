
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using DialecticArena.Interaction;
using DialecticArena.Models;
using DialecticArena.Evaluation;

namespace DialecticArena.Api;

public static class InteractionEndpoints
{
    public static void MapInteractionEndpoints(this WebApplication app)
    {
        // ------------------------------------------
        // POST /api/debate
        // ------------------------------------------

        app.MapPost("/api/debate", async (
            [FromBody] DebateRequest request,
            InteractionCoordinator coordinator) =>
        {
            if (string.IsNullOrWhiteSpace(request.Topic))
            {
                return Results.BadRequest(new
                {
                    Error = "Topic cannot be empty."
                });
            }

            var responsesPerAgent = Math.Clamp(
                request.ResponsesPerAgent ?? 3, 1, 5);

            var totalTurns = request.Mode == InteractionMode.Adversarial
                ? responsesPerAgent * 2
                : Math.Clamp(request.MaxTurns ?? 20, 2, 50);

            var transcript = new List<DebateTurn>();

            for (var turn = 1; turn <= totalTurns; turn++)
            {
                var debateTurn = await coordinator.GenerateTurnAsync(
                    request.Topic,
                    turn,
                    totalTurns,
                    transcript,
                    request.Mode);

                transcript.Add(debateTurn);
            }

            return Results.Ok(new
            {
                Topic = request.Topic,
                Mode = request.Mode,
                ResponsesPerAgent = responsesPerAgent,
                TotalTurns = transcript.Count,
                Turns = transcript
            });
        });

        // ------------------------------------------
        // POST /api/debate/evaluate
        // ------------------------------------------
        app.MapPost("/api/debate/evaluate", async (
            [FromBody] EvaluationRequest request,
            HttpContext context,
            DialecticEvaluator evaluator) =>
        {
            if (string.IsNullOrWhiteSpace(request.Topic))
            {
                return Results.BadRequest(new
                {
                    Error = "Topic cannot be empty."
                });
            }

            if (request.Turns is null || request.Turns.Count == 0)
            {
                return Results.BadRequest(new
                {
                    Error = "The transcript cannot be empty."
                });
            }

            var report = await evaluator.EvaluateAsync(
                request.Topic,
                request.Mode.ToString(),
                request.Turns,
                context.RequestAborted);

            return Results.Ok(report);
        });

        // ------------------------------------------
        // POST /api/debate/stream
        // ------------------------------------------

        app.MapPost("/api/debate/stream", async (
            [FromBody] DebateRequest request,
            HttpContext context,
            InteractionCoordinator coordinator) =>
        {
            if (string.IsNullOrWhiteSpace(request.Topic))
            {
                context.Response.StatusCode = 400;

                await context.Response.WriteAsJsonAsync(new
                {
                    Error = "Topic cannot be empty."
                });

                return;
            }

            var cancellationToken = context.RequestAborted;

            context.Response.Headers.ContentType = "text/event-stream";
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.Headers.Connection = "keep-alive";

            var responsesPerAgent = Math.Clamp(
                request.ResponsesPerAgent ?? 3, 1, 5);

            var totalTurns = request.Mode == InteractionMode.Adversarial
                ? responsesPerAgent * 2
                : Math.Clamp(request.MaxTurns ?? 20, 2, 50);

            var transcript = new List<DebateTurn>();

            try
            {
                for (var turn = 1; turn <= totalTurns; turn++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var debateTurn = await coordinator.GenerateTurnAsync(
                        request.Topic,
                        turn,
                        totalTurns,
                        transcript,
                        request.Mode,
                        cancellationToken);

                    transcript.Add(debateTurn);

                    var payload = new
                    {
                        type = "turn",
                        turn = debateTurn.Turn,
                        agent = debateTurn.Agent,
                        model = debateTurn.Model,
                        argument = debateTurn.Argument
                    };

                    await context.Response.WriteAsync(
                        $"data: {JsonSerializer.Serialize(payload)}\n\n",
                        cancellationToken);

                    await context.Response.Body.FlushAsync(
                        cancellationToken);
                }

                var completedPayload = new
                {
                    type = "completed",
                    totalTurns = transcript.Count
                };

                await context.Response.WriteAsync(
                    $"data: {JsonSerializer.Serialize(completedPayload)}\n\n",
                    cancellationToken);

                await context.Response.Body.FlushAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The browser disconnected or requested a stop.
            }
            catch (Exception ex)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    var errorPayload = new
                    {
                        type = "error",
                        message = ex.Message
                    };

                    await context.Response.WriteAsync(
                        $"data: {JsonSerializer.Serialize(errorPayload)}\n\n");

                    await context.Response.Body.FlushAsync();
                }
            }
        });
    }
}
