using MusicBox.Application.Repositories;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace MusicBox.Infrastructure.Audio
{
    public class FfmpegAudioConverterService : IAudioConverterService
    {
        private readonly string _ffmpegPath;

        public FfmpegAudioConverterService(string ffmpegPath = "/usr/bin/ffmpeg")
        {
            _ffmpegPath = ffmpegPath;
        }

        public async Task<string> ConvertToMp3Async(string inputFilePath, string outputDirectory, Guid jobId, CancellationToken ct = default)
        {
            if (!File.Exists(inputFilePath))
                throw new FileNotFoundException("No se encontró el archivo origen para convertir.", inputFilePath);

            Directory.CreateDirectory(outputDirectory);
            string outputFilePath = Path.Combine(outputDirectory, $"{jobId}.mp3");

            // -y: sobrescribir si existe | -vn: descartar vídeo | -ab 192k: bitrate MP3
            var startInfo = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-y -i \"{inputFilePath}\" -vn -acodec libmp3lame -ab 192k \"{outputFilePath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            process.Start();

            // Leer stderr de forma asíncrona (FFmpeg escribe su log en stderr)
            string errorOutput = await process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);

            if (process.ExitCode != 0 || !File.Exists(outputFilePath))
            {
                throw new InvalidOperationException($"FFmpeg falló con código {process.ExitCode}: {errorOutput}");
            }

            return outputFilePath; // Ej: /app/output/123e4567.mp3
        }
    }
}
