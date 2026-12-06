using Microsoft.AspNetCore.Http.HttpResults;
using MongoDB.Bson;
using MongoDB.Driver;
using MusicBox.Application.Features.ConvertAudio;
using MusicBox.Application.Features.GetJobStatus;
using MusicBox.Application.Repositories;
using MusicBox.Infrastructure.Messaging;
using MusicBox.Infrastructure.Mongo;
using RabbitMQ.Client;
using System.Text.Json.Serialization;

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

// Configurar RabbitMQ
var rabbitMQOptions = builder.Configuration.GetSection("RabbitMQ").Get<RabbitMQOptions>()
    ?? throw new InvalidOperationException("Falta la configuración de RabbitMQ.");



builder.Services.AddScoped<IJobRepository, MongoJobRepository>();
builder.Services.AddScoped<CreateJobHandler>();
builder.Services.AddScoped<GetJobStatusHandler>();
// Configurar RabbitMQ
builder.Services.AddSingleton(rabbitMQOptions);
builder.Services.AddSingleton(new RabbitMQConnectionFactory(rabbitMQOptions));
builder.Services.AddSingleton<IConnection>(services =>
{
    var factory = services.GetRequiredService<RabbitMQConnectionFactory>();
    return factory.CreateConnection();
});

builder.Services.AddScoped<IJobMessagePublisher, RabbitMQJobPublisher>();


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

app.MapGet("/api/jobs/{id}", async Task<Results<Ok<JobStatusResponse>, NotFound>> (
    Guid id,
    GetJobStatusHandler handler,
    CancellationToken cancellationToken) =>
{
    var job = await handler.HandleAsync(id, cancellationToken);

    if (job == null)
        return TypedResults.NotFound();

    return TypedResults.Ok(new JobStatusResponse(job.Id, job.SourceUrl, job.Status.ToString(), job.CreatedAtUtc));
});

app.Run();

// --- Modelos de Petición y Respuesta ---
public record ConvertRequest(string? SourceUrl);
public record ConvertResponse(Guid JobId, string Status);
public record ErrorResponse(string Error);
public record JobStatusResponse(Guid JobId, string SourceUrl, string Status, DateTime CreatedAtUtc);

// --- Contexto de Serialización JSON (al final de Program.cs) ---
[JsonSerializable(typeof(ConvertRequest))]
[JsonSerializable(typeof(ConvertResponse))]
[JsonSerializable(typeof(ErrorResponse))]
[JsonSerializable(typeof(JobStatusResponse))]
internal partial class AppJsonSerializerContext : JsonSerializerContext
{
}
