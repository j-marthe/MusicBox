using MongoDB.Bson;
using MongoDB.Driver;
using MusicBox.Infrastructure.Mongo;
using MusicBox.Infrastructure.Messaging;
using MusicBox.Infrastructure.Audio;
using MusicBox.Infrastructure.Video;
using MusicBox.Worker.Services;
using RabbitMQ.Client;

string mongoConnectionString =
    Environment.GetEnvironmentVariable("ConnectionStrings__MongoDb")
    ?? "mongodb://admin:admin@localhost:27017/?authSource=admin";

string rabbitMQHost = Environment.GetEnvironmentVariable("RabbitMQ__Host") ?? "localhost";
int rabbitMQPort = int.Parse(Environment.GetEnvironmentVariable("RabbitMQ__Port") ?? "5672");
string rabbitMQUsername = Environment.GetEnvironmentVariable("RabbitMQ__Username") ?? "guest";
string rabbitMQPassword = Environment.GetEnvironmentVariable("RabbitMQ__Password") ?? "guest";

// Rutas de trabajo - mapeadas a volúmenes Docker
string tempFolder = Environment.GetEnvironmentVariable("TEMP_FOLDER") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
    "Descargas",
    "musicbox_temp");

string outputFolder = Environment.GetEnvironmentVariable("OUTPUT_FOLDER") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
    "Descargas",
    "musicbox_output");

Console.WriteLine("Iniciando Worker...");

try
{
    // Crear directorios si no existen
    Directory.CreateDirectory(tempFolder);
    Directory.CreateDirectory(outputFolder);
    Console.WriteLine($"Carpeta temporal: {tempFolder}");
    Console.WriteLine($"Carpeta de salida: {outputFolder}");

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

    // Instanciar servicios de procesamiento
    var downloaderService = new YtDlpDownloaderService();
    var converterService = new FfmpegAudioConverterService();

    // Iniciar servicio de procesamiento
    Console.WriteLine("Iniciando servicio de procesamiento...");
    var processingService = new JobProcessingService(
        connection, 
        jobRepository, 
        downloaderService, 
        converterService,
        tempFolder,
        outputFolder);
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
