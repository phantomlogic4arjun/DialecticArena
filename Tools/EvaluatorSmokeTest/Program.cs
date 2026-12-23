using System.Text.Json;
using DialecticArena.Evaluation;
using DialecticArena.Infrastructure;
using DialecticArena.Models;

using var httpClient = new HttpClient
{
    Timeout = TimeSpan.FromMinutes(3)
};

var modelClient = new OllamaClient(httpClient);
var evaluator = new DialecticEvaluator(modelClient);

var transcript = new List<DebateTurn>
{
    new(
        1,
        "The Analyst",
        "qwen3:8b",
        "Free will may be an illusion because our decisions are influenced by prior causes, biology and environment. However, we should distinguish between being influenced and being completely determined."
    ),
    new(
        2,
        "The Challenger",
        "gemma3:4b",
        "Even if our decisions have prior causes, that does not necessarily make free will meaningless. Perhaps freedom is not the absence of influence, but the ability to reflect on those influences and act according to our reasoning."
    )
};

Console.WriteLine("Starting evaluation with Qwen 3 8B...");

var report = await evaluator.EvaluateAsync(
    "Does free will exist?",
    "Adversarial",
    transcript);

Console.WriteLine("\nEvaluation completed.\n");

Console.WriteLine(
    JsonSerializer.Serialize(
        report,
        new JsonSerializerOptions
        {
            WriteIndented = true
        }));
