
using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using DialecticArena.Api;
using DialecticArena.Interaction;
using DialecticArena.Infrastructure;
using DialecticArena.Evaluation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter());
});

builder.Services.AddHttpClient<OllamaClient>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(3);
});

// Keep the evaluator connected to local Ollama.
builder.Services.AddTransient<IModelClient>(services =>
    services.GetRequiredService<OllamaClient>());

// Configure OpenRouter separately.
builder.Services.AddHttpClient<OpenRouterClient>((services, client) =>
{
    var apiKey = builder.Configuration["OpenRouter:ApiKey"];

    if (string.IsNullOrWhiteSpace(apiKey))
    {
        throw new InvalidOperationException(
            "OpenRouter API key is not configured.");
    }

    client.BaseAddress = new Uri("https://openrouter.ai/api/v1/");
    client.Timeout = TimeSpan.FromMinutes(3);
    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", apiKey);
});

builder.Services.AddScoped<ModelClientResolver>(services =>
    new ModelClientResolver(
        services.GetRequiredService<OllamaClient>(),
        services.GetRequiredService<OpenRouterClient>()));
builder.Services.AddHttpClient("OllamaCatalog", client =>
{
    client.BaseAddress = new Uri("http://localhost:11434/");
    client.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddHttpClient("OpenRouterCatalog", client =>
{
    client.BaseAddress = new Uri("https://openrouter.ai/api/v1/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<InteractionCoordinator>();
builder.Services.AddScoped<DialecticEvaluator>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapInteractionEndpoints();
app.MapModelEndpoints();

app.Run();

