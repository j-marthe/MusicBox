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
    private IModel? _channel;

    public JobProcessingService(IConnection connection, IJobRepository jobRepository, string queueName = "music-box-jobs")
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _jobRepository = jobRepository ?? throw new ArgumentNullException(nameof(jobRepository));
        _queueName = queueName;
    }

    public void Start()
    {
        try
        {
            _channel = _connection.CreateModel();
            Console.WriteLine("[DEBUG] Canal creado");

            _channel.QueueDeclare(
                queue: _queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);
            Console.WriteLine("[DEBUG] Cola declarada");

            _channel.BasicQos(0, 1, false);
            Console.WriteLine("[DEBUG] QoS configurado");

            var consumer = new EventingBasicConsumer(_channel);
            Console.WriteLine("[DEBUG] Consumer creado");

            consumer.Received += (ch, ea) =>
            {
                Console.WriteLine("[HANDLER DISPATCH] Mensaje disparado!");
                try
                {
                    byte[] messageBody = ea.Body.ToArray();
                    string messageText = Encoding.UTF8.GetString(messageBody);
                    Console.WriteLine($"[MESSAGE] Contenido: {messageText}");

                    var message = JsonSerializer.Deserialize<JobMessage>(messageText);

                    if (message == null)
                    {
                        Console.WriteLine("[ERROR] Mensaje JSON nulo");
                        _channel?.BasicNack(ea.DeliveryTag, false, false);
                        return;
                    }

                    Console.WriteLine($"[PROCESS] Procesando trabajo: {message.JobId}");

                    // Cambiar a Processing
                    var job = _jobRepository.GetByIdAsync(message.JobId, CancellationToken.None).Result;
                    if (job != null)
                    {
                        _jobRepository.UpdateAsync(job.WithStatus(JobStatus.Processing), CancellationToken.None).Wait();
                        Console.WriteLine($"[STATE] Cambiado a Processing: {message.JobId}");
                    }

                    // Simular procesamiento
                    System.Threading.Thread.Sleep(2000);
                    Console.WriteLine($"[DONE] Procesamiento completado");

                    // Cambiar a Completed
                    job = _jobRepository.GetByIdAsync(message.JobId, CancellationToken.None).Result;
                    if (job != null)
                    {
                        _jobRepository.UpdateAsync(job.WithStatus(JobStatus.Completed), CancellationToken.None).Wait();
                        Console.WriteLine($"[STATE] Cambiado a Completed: {message.JobId}");
                    }

                    _channel?.BasicAck(ea.DeliveryTag, false);
                    Console.WriteLine($"[ACK] Mensaje confirmado: {message.JobId}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[EXCEPTION] Error en handler: {ex.Message}");
                    Console.WriteLine($"[STACKTRACE] {ex.StackTrace}");
                    _channel?.BasicNack(ea.DeliveryTag, false, true);
                }
            };

            Console.WriteLine("[DEBUG] Registrando consumer con BasicConsume...");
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
            Console.WriteLine($"[STACKTRACE] {ex.StackTrace}");
            throw;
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