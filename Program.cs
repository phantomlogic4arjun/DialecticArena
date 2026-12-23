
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

builder.Services.AddTransient<IModelClient>(services =>
    services.GetRequiredService<OllamaClient>());

builder.Services.AddScoped<InteractionCoordinator>();
builder.Services.AddScoped<DialecticEvaluator>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapInteractionEndpoints();

app.Run();
