using MusicBox.Application.Repositories;
using MusicBox.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace MusicBox.Application.Features.GetJobStatus
{
    public sealed class GetJobStatusHandler
    {
        private readonly IJobRepository _jobRepository;

        public GetJobStatusHandler(IJobRepository jobRepository)
        {
            _jobRepository = jobRepository;
        }

        public async Task<Job?> HandleAsync(Guid jobId, CancellationToken cancellationToken)
        {
            return await _jobRepository.GetByIdAsync(jobId, cancellationToken);
        }
    }
}
