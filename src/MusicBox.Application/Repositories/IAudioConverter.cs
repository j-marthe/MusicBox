using System;
using System.Collections.Generic;
using System.Text;

namespace MusicBox.Application.Repositories
{
    public interface IAudioConverterService
    {
        /// <summary>
        /// Convierte el archivo descargado a formato MP3 y devuelve la ruta final.
        /// </summary>
        Task<string> ConvertToMp3Async(string inputFilePath, string outputDirectory, Guid jobId, CancellationToken ct = default);
    }
}
