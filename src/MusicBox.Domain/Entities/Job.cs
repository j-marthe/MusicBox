using System;
using System.Collections.Generic;
using System.Text;
using MusicBox.Domain.Enums;

namespace MusicBox.Domain.Entities
{
    public sealed record Job(
        Guid Id,
        string SourceUrl,
        JobStatus Status,
        DateTime CreatedAtUtc)
    {
        public static Job Create(string sourceUrl)
        {
            return new Job(
                Guid.NewGuid(),
                sourceUrl,
                JobStatus.Pending,
                DateTime.UtcNow);
        }

        public Job WithStatus(JobStatus newStatus)
        {
            return this with { Status = newStatus };
        }
    }
}
