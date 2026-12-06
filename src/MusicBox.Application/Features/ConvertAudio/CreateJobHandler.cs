using System;
using System.Collections.Generic;
using System.Text;

using MusicBox.Application.Repositories;
using MusicBox.Domain.Entities;

namespace MusicBox.Application.Features.ConvertAudio;

public sealed class CreateJobHandler
{
    private readonly IJobRepository _jobRepository;
    private readonly IJobMessagePublisher _messagePublisher;

    public CreateJobHandler(IJobRepository jobRepository, IJobMessagePublisher messagePublisher)
    {
        _jobRepository = jobRepository;
        _messagePublisher = messagePublisher;
    }

    public async Task<Job> HandleAsync(
        string? sourceUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sourceUrl))
        {
            throw new InvalidSourceUrlException(
                "Debes introducir una URL.");
        }

        string trimmedUrl = sourceUrl.Trim();

        if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidSourceUrlException(
                "La URL debe ser absoluta y utilizar HTTP o HTTPS.");
        }

        Job job = Job.Create(trimmedUrl);

        // Guardar el trabajo en la base de datos
        await _jobRepository.SaveAsync(job, cancellationToken);
        // Publica el mensaje del trabajo en la cola para que el worker lo procese
        await _messagePublisher.PublishJobAsync(job.Id, job.SourceUrl, cancellationToken);

        return job;
    }
}

public sealed class InvalidSourceUrlException : Exception
{
    public InvalidSourceUrlException(string message) : base(message)
    {
    }
}
