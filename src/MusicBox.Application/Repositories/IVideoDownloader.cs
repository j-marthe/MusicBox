using System;
using System.Collections.Generic;
using System.Text;

namespace MusicBox.Application.Repositories
{
    public interface IVideoDownloaderService
    {
        /// <summary>
        /// Descarga el mejor stream de audio/vídeo y devuelve la ruta del archivo temporal.
        /// </summary>
        Task<string> DownloadAsync(string sourceUrl, string outputDirectory, Guid jobId, CancellationToken ct = default);
    }
}
