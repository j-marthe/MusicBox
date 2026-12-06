using System;
using System.Collections.Generic;
using System.Text;

namespace MusicBox.Application.Repositories
{
    /// <summary>
    /// En otra versión esto debería de estar en la carpeta Port 
    /// (Puerto de salida que define cómo la aplicación publica mensajes de trabajos.)
    /// La implementación real (RabbitMQ, Azure Service Bus, etc.) se proporciona desde Infrastructure.
    /// </summary>
    public interface IJobMessagePublisher
    {
        /// <summary>
        /// Publica un mensaje de trabajo para ser procesado de forma asíncrona.
        /// </summary>
        /// <param name="jobId">Identificador único del trabajo.</param>
        /// <param name="sourceUrl">URL del contenido a procesar.</param>
        /// <param name="cancellationToken">Token de cancelación.</param>
        Task PublishJobAsync(Guid jobId, string sourceUrl, CancellationToken cancellationToken);
    }
}
