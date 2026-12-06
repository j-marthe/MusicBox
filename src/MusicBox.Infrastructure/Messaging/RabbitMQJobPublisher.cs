using System;
using System.Collections.Generic;
using System.Text;
using MusicBox.Application.Repositories;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace MusicBox.Infrastructure.Messaging
{
    /// <summary>
    /// Implementación de IJobMessagePublisher usando RabbitMQ.
    /// </summary>
    public sealed class RabbitMQJobPublisher : IJobMessagePublisher
    {
        private readonly IConnection _connection;
        private readonly string _queueName;

        public RabbitMQJobPublisher(IConnection connection, string queueName = "music-box-jobs")
        {
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _queueName = queueName;
        }

        public async Task PublishJobAsync(Guid jobId, string sourceUrl, CancellationToken cancellationToken)
        {
            using var channel = _connection.CreateModel();

            // Declarar la cola (si no existe, la crea). Asegura que la cola esté disponible antes de publicar el mensaje.
            channel.QueueDeclare(
                queue: _queueName,       
                durable: true,           // La cola persiste incluso si RabbitMQ se reinicia
                exclusive: false,        // Otros consumidores pueden usarla
                autoDelete: false,       // No se elimina cuando no hay consumidores
                arguments: null);

            // Crear el mensaje
            var message = new JobMessage { JobId = jobId, SourceUrl = sourceUrl };
            byte[] messageBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

            // Propiedades del mensaje
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;  // El mensaje persiste en disco
            properties.ContentType = "application/json";

            // Publicar
            channel.BasicPublish(
                exchange: "",              // Exchange vacío = enviar directamente a la cola
                routingKey: _queueName,    // Nombre de la cola
                basicProperties: properties,
                body: messageBody);

            await Task.CompletedTask;
        }

        /// <summary>
        /// Modelo del mensaje que se envía por la cola.
        /// </summary>
        private record JobMessage
        {
            public Guid JobId { get; init; }
            public string SourceUrl { get; init; } = null!;
        }
    }
}
