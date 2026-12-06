using MongoDB.Bson;
using MongoDB.Driver;
using MusicBox.Infrastructure.Mongo;
using MusicBox.Infrastructure.Messaging;
using MusicBox.Worker.Services;
using RabbitMQ.Client;

string mongoConnectionString =
    Environment.GetEnvironmentVariable("ConnectionStrings__MongoDb")
    ?? "mongodb://admin:admin@localhost:27017/?authSource=admin";

string rabbitMQHost = Environment.GetEnvironmentVariable("RabbitMQ__Host") ?? "localhost";
int rabbitMQPort = int.Parse(Environment.GetEnvironmentVariable("RabbitMQ__Port") ?? "5672");
string rabbitMQUsername = Environment.GetEnvironmentVariable("RabbitMQ__Username") ?? "guest";
string rabbitMQPassword = Environment.GetEnvironmentVariable("RabbitMQ__Password") ?? "guest";

Console.WriteLine("Iniciando Worker...");

try
{
    // Configurar MongoDB
    Console.WriteLine($"Conectando a MongoDB: {mongoConnectionString}");
    var mongoClient = new MongoClient(mongoConnectionString);
    var mongoCollection = mongoClient
        .GetDatabase("musicbox")
        .GetCollection<BsonDocument>("jobs");
    var jobRepository = new MongoJobRepository(mongoCollection);
    Console.WriteLine("MongoDB conectado");

    // Configurar RabbitMQ
    Console.WriteLine($"Conectando a RabbitMQ: {rabbitMQHost}:{rabbitMQPort}");
    var rabbitMQOptions = new RabbitMQOptions
    {
        Host = rabbitMQHost,
        Port = rabbitMQPort,
        Username = rabbitMQUsername,
        Password = rabbitMQPassword
    };

    var connectionFactory = new RabbitMQConnectionFactory(rabbitMQOptions);
    var connection = connectionFactory.CreateConnection();

    // Verificar que la conexión está abierta
    if (!connection.IsOpen)
    {
        Console.WriteLine("La conexión a RabbitMQ no se abrió correctamente");
        return;
    }
    Console.WriteLine("RabbitMQ conectado");

    // Iniciar servicio de procesamiento
    Console.WriteLine("Iniciando servicio de procesamiento...");
    var processingService = new JobProcessingService(connection, jobRepository);
    processingService.Start();

    Console.WriteLine("Worker iniciado. Esperando trabajos...");
    Console.WriteLine("Presiona Ctrl+C para salir.");

    // Mantener el proceso vivo
    var cancellationTokenSource = new CancellationTokenSource();
    Console.CancelKeyPress += (s, e) =>
    {
        e.Cancel = true;
        Console.WriteLine("\n Deteniendo Worker...");
        cancellationTokenSource.Cancel();
    };

    // Esperar indefinidamente
    await Task.Delay(Timeout.Infinite, cancellationTokenSource.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Worker detenido por el usuario.");
}
catch (Exception ex)
{
    Console.WriteLine($"Error fatal en Worker: {ex.Message}");
    Console.WriteLine($"StackTrace: {ex.StackTrace}");
}
finally
{
    Console.WriteLine("Worker terminado.");
}