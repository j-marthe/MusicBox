using MongoDB.Bson;
using MongoDB.Driver;
using MusicBox.Application.Repositories;
using MusicBox.Domain.Entities;
using MusicBox.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace MusicBox.Infrastructure.Mongo;

public sealed class MongoJobRepository : IJobRepository
{
    private readonly IMongoCollection<BsonDocument> _collection;

    public MongoJobRepository(IMongoCollection<BsonDocument> collection)
    {
        _collection = collection;
    }

    public Task SaveAsync(Job job, CancellationToken cancellationToken)
    {
        var document = new BsonDocument
        {
            { "_id", job.Id.ToString() },
            { "sourceUrl", job.SourceUrl },
            { "status", job.Status.ToString() },
            { "createdAtUtc", new BsonDateTime(job.CreatedAtUtc) }
        };

        return _collection.InsertOneAsync(
            document,
            cancellationToken: cancellationToken);
    }

    public async Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var document = await _collection
            .Find(Builders<BsonDocument>.Filter.Eq("_id", id.ToString()))
            .FirstOrDefaultAsync(cancellationToken);

        if (document == null)
            return null;

        return new Job(
            Guid.Parse(document["_id"].AsString),
            document["sourceUrl"].AsString,
            Enum.Parse<JobStatus>(document["status"].AsString),
            document["createdAtUtc"].ToUniversalTime());
    }

    public Task UpdateAsync(Job job, CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("_id", job.Id.ToString());
        var update = Builders<BsonDocument>.Update
            .Set("status", job.Status.ToString());

        return _collection.UpdateOneAsync(
            filter,
            update,
            cancellationToken: cancellationToken);
    }
}
