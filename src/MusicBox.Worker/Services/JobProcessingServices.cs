using MusicBox.Application.Repositories;
using MusicBox.Domain.Enums;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace MusicBox.Worker.Services;

public sealed class JobProcessingService : IDisposable
{
    private readonly IConnection _connection;
    private readonly IJobRepository _jobRepository;
    private readonly string _queueName;
    private readonly string _tempFolder;
    private readonly string _outputFolder;
    private IModel? _channel;
    private readonly IVideoDownloaderService _downloaderService;
    private readonly IAudioConverterService _converterService;

    public JobProcessingService(IConnection connection, IJobRepository jobRepository, IVideoDownloaderService downloaderService, IAudioConverterService converterService, string tempFolder, string outputFolder, string queueName = "music-box-jobs")
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _jobRepository = jobRepository ?? throw new ArgumentNullException(nameof(jobRepository));
        _downloaderService = downloaderService ?? throw new ArgumentNullException(nameof(downloaderService));
        _converterService = converterService ?? throw new ArgumentNullException(nameof(converterService));
        _tempFolder = tempFolder ?? throw new ArgumentNullException(nameof(tempFolder));
        _outputFolder = outputFolder ?? throw new ArgumentNullException(nameof(outputFolder));
        _queueName = queueName;
    }

    public void Start()
    {
        try
        {
            _channel = _connection.CreateModel();
            _channel.QueueDeclare(
                queue: _queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            _channel.BasicQos(0, 1, false);

            // Usamos AsyncEventingBasicConsumer para soportar async/await nativo
            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.Received += OnMessageReceivedAsync;

            _channel.BasicConsume(
                queue: _queueName,
                autoAck: false,
                consumerTag: "job-processor",
                consumer: consumer);

            Console.WriteLine($"Worker escuchando en la cola: {_queueName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[FATAL] Error en Start: {ex.Message}");
            throw;
        }
    }

    private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs ea)
    {
        string? rawDownloadedFile = null;
        Guid? jobId = null;

        try
        {
            string messageText = Encoding.UTF8.GetString(ea.Body.ToArray());
            var message = JsonSerializer.Deserialize<JobMessage>(messageText);

            if (message == null)
            {
                Console.WriteLine("[ERROR] Mensaje JSON nulo");
                _channel?.BasicNack(ea.DeliveryTag, false, false);
                return;
            }

            jobId = message.JobId;
            Console.WriteLine($"[PROCESS] Iniciando trabajo: {message.JobId}");

            // 1. Actualizar estado a Processing
            var job = await _jobRepository.GetByIdAsync(message.JobId, CancellationToken.None);
            if (job != null)
            {
                await _jobRepository.UpdateAsync(job.WithStatus(JobStatus.Processing), CancellationToken.None);
            }

            // 2. Paso 1: Descargar archivo bruto
            Console.WriteLine($"[DOWNLOAD] Descargando desde {message.SourceUrl}...");
            rawDownloadedFile = await _downloaderService.DownloadAsync(message.SourceUrl, _tempFolder, message.JobId);

            // 3. Paso 2: Convertir a MP3
            Console.WriteLine($"[CONVERT] Convirtiendo {rawDownloadedFile} a MP3...");
            string mp3FilePath = await _converterService.ConvertToMp3Async(rawDownloadedFile, _outputFolder, message.JobId);

            // 4. Actualizar estado a Completed
            job = await _jobRepository.GetByIdAsync(message.JobId, CancellationToken.None);
            if (job != null)
            {
                await _jobRepository.UpdateAsync(job.WithStatus(JobStatus.Completed), CancellationToken.None);
            }

            _channel?.BasicAck(ea.DeliveryTag, false);
            Console.WriteLine($"[ACK] Trabajo completado: {message.JobId} -> {mp3FilePath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EXCEPTION] Error procesando mensaje: {ex.Message}");
            Console.WriteLine($"[STACKTRACE] {ex.StackTrace}");

            // Marcar el trabajo como Failed
            if (jobId.HasValue)
            {
                try
                {
                    var job = await _jobRepository.GetByIdAsync(jobId.Value, CancellationToken.None);
                    if (job != null)
                    {
                        await _jobRepository.UpdateAsync(job.WithStatus(JobStatus.Failed), CancellationToken.None);
                        Console.WriteLine($"[FAILED] Trabajo marcado como Failed: {jobId.Value}");
                    }
                }
                catch (Exception updateEx)
                {
                    Console.WriteLine($"[ERROR] No se pudo marcar como Failed: {updateEx.Message}");
                }
            }

            // No reencolar el mensaje (requeue: false) para evitar bucle infinito
            _channel?.BasicNack(ea.DeliveryTag, false, requeue: false);
        }
        finally
        {
            // 5. Limpieza del archivo temporal crudo para no llenar el disco del contenedor
            if (!string.IsNullOrEmpty(rawDownloadedFile) && File.Exists(rawDownloadedFile))
            {
                try { File.Delete(rawDownloadedFile); } catch { /* Ignorar error de borrado */ }
            }
        }
    }

    public void Dispose()
    {
        _channel?.Dispose();
    }

    private record JobMessage
    {
        public Guid JobId { get; init; }
        public string SourceUrl { get; init; } = null!;
    }
}