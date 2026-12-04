using System;
using System.Collections.Generic;
using System.Text;

using MongoDB.Bson;
using MongoDB.Driver;
using MusicBox.Application.Repositories;
using MusicBox.Domain.Entities;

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
}