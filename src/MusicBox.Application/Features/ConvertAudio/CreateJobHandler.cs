using System;
using System.Collections.Generic;
using System.Text;

using MusicBox.Application.Repositories;
using MusicBox.Domain.Entities;

namespace MusicBox.Application.Features.ConvertAudio;

public sealed class CreateJobHandler
{
    private readonly IJobRepository _jobRepository;

    public CreateJobHandler(IJobRepository jobRepository)
    {
        _jobRepository = jobRepository;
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

        await _jobRepository.SaveAsync(job, cancellationToken);

        return job;
    }
}

public sealed class InvalidSourceUrlException : Exception
{
    public InvalidSourceUrlException(string message) : base(message)
    {
    }
}
