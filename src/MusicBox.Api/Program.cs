using Microsoft.AspNetCore.Http.HttpResults;
using System.Text.Json.Serialization;
using MongoDB.Bson;
using MongoDB.Driver;
using MusicBox.Application.Features.ConvertAudio;
using MusicBox.Application.Repositories;
using MusicBox.Infrastructure.Mongo;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});

builder.Services.AddOpenApi();

string mongoConnectionString =
    builder.Configuration.GetConnectionString("MongoDb")
    ?? throw new InvalidOperationException(
        "Falta la cadena de conexión ConnectionStrings:MongoDb.");

builder.Services.AddSingleton<IMongoClient>(
    _ => new MongoClient(mongoConnectionString));

builder.Services.AddSingleton<IMongoCollection<BsonDocument>>(services =>
{
    IMongoClient client = services.GetRequiredService<IMongoClient>();

    return client
        .GetDatabase("musicbox")
        .GetCollection<BsonDocument>("jobs");
});

builder.Services.AddScoped<IJobRepository, MongoJobRepository>();
builder.Services.AddScoped<CreateJobHandler>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapPost("/api/convert", async Task<Results<Ok<ConvertResponse>, BadRequest<ErrorResponse>>> (
    ConvertRequest request,
    CreateJobHandler handler,
    CancellationToken cancellationToken) =>
{
    try
    {
        var result = await handler.HandleAsync(request.SourceUrl, cancellationToken);

        var response = new ConvertResponse(result.Id, result.Status.ToString());
        return TypedResults.Ok(response);
    }
    catch (InvalidSourceUrlException ex)
    {
        return TypedResults.BadRequest(new ErrorResponse(ex.Message));
    }
});

app.Run();

// --- Modelos de Petición y Respuesta ---
public record ConvertRequest(string? SourceUrl);
public record ConvertResponse(Guid JobId, string Status);
public record ErrorResponse(string Error);

// --- Contexto de Serialización JSON (al final de Program.cs) ---
[JsonSerializable(typeof(ConvertRequest))]
[JsonSerializable(typeof(ConvertResponse))]
[JsonSerializable(typeof(ErrorResponse))]
internal partial class AppJsonSerializerContext : JsonSerializerContext
{
}
