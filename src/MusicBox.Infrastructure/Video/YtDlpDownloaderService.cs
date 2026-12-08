using MusicBox.Application.Repositories;
using System;
using System.Collections.Generic;
using System.Text;
using YoutubeDLSharp;
using YoutubeDLSharp.Options;

namespace MusicBox.Infrastructure.Video
{
    public class YtDlpDownloaderService : IVideoDownloaderService
    {
        private readonly string _ytDlpPath;

        public YtDlpDownloaderService(string ytDlpPath = "/usr/local/bin/yt-dlp")
        {
            _ytDlpPath = ytDlpPath;
        }

        public async Task<string> DownloadAsync(string sourceUrl, string outputDirectory, Guid jobId, CancellationToken ct = default)
        {
            Directory.CreateDirectory(outputDirectory);

            var ytdl = new YoutubeDL
            {
                YoutubeDLPath = _ytDlpPath,
                OutputFolder = outputDirectory,
                // Guardamos con el JobId para tener control exacto del archivo generado
                OutputFileTemplate = $"{jobId}_raw.%(ext)s"
            };

            var options = new OptionSet
            {
                Format = "bestaudio/best",
                NoPlaylist = true
            };

            // RunVideoDownload descarga el stream sin pasar por FFmpeg
            var result = await ytdl.RunVideoDownload(sourceUrl, overrideOptions: options, ct: ct);

            if (!result.Success || string.IsNullOrWhiteSpace(result.Data))
            {
                var errors = string.Join(" | ", result.ErrorOutput);
                throw new InvalidOperationException($"Fallo en la descarga de yt-dlp para {sourceUrl}: {errors}");
            }

            return result.Data; // Ej: /app/temp/123e4567_raw.webm
        }
    }
}
