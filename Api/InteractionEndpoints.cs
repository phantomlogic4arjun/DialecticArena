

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
                    request.Mode,
                    analystModel: request.AnalystModel,
                    challengerModel: request.ChallengerModel);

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

                    var isAnalyst = turn % 2 != 0;

                    var agentName = isAnalyst
                        ? "The Analyst"
                        : "The Challenger";

                    var selectedModel = isAnalyst
                        ? request.AnalystModel
                        : request.ChallengerModel;

                    var modelName = selectedModel?.Model
                        ?? (isAnalyst ? "qwen3:8b" : "gemma3:4b");

                    await WriteEventAsync(
                        context,
                        new
                        {
                            type = "start",
                            turn,
                            agent = agentName,
                            model = modelName
                        },
                        cancellationToken);

                    var debateTurn = await coordinator.StreamTurnAsync(
                        request.Topic,
                        turn,
                        totalTurns,
                        transcript,
                        request.Mode,
                        async chunk =>
                        {
                            await WriteEventAsync(
                                context,
                                new
                                {
                                    type = "token",
                                    turn,
                                    content = chunk
                                },
                                cancellationToken);
                        },
                        cancellationToken,
                        request.AnalystModel,
                        request.ChallengerModel);

                    transcript.Add(debateTurn);

                    await WriteEventAsync(
                        context,
                        new
                        {
                            type = "turn_completed",
                            turn = debateTurn.Turn,
                            agent = debateTurn.Agent,
                            model = debateTurn.Model,
                            argument = debateTurn.Argument
                        },
                        cancellationToken);
                }

                await WriteEventAsync(
                    context,
                    new
                    {
                        type = "completed",
                        totalTurns = transcript.Count
                    },
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The browser disconnected or requested a stop.
            }
            catch (Exception ex)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    await WriteEventAsync(
                        context,
                        new
                        {
                            type = "error",
                            message = ex.Message
                        },
                        CancellationToken.None);
                }
            }
        });
    }

    private static async Task WriteEventAsync(
        HttpContext context,
        object payload,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload);

        await context.Response.WriteAsync(
            $"data: {json}\n\n",
            cancellationToken);

        await context.Response.Body.FlushAsync(cancellationToken);
    }
}


