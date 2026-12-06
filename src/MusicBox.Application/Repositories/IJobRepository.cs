using System;
using System.Collections.Generic;
using System.Text;
using MusicBox.Domain.Entities;

namespace MusicBox.Application.Repositories
{

    public interface IJobRepository
    {
        Task SaveAsync(Job job, CancellationToken cancellationToken);
        Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
        Task UpdateAsync(Job job, CancellationToken cancellationToken);
    }
}
