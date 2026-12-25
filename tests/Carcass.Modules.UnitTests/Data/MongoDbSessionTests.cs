// MIT License
//
// Copyright (c) 2022-2026 Serhii Kokhan
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.MongoDb.Entities.Abstracts;
using Carcass.Data.MongoDb.Sessions;
using Carcass.Data.MongoDb.Sessions.Abstracts;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Data;

public sealed class MongoDbSessionTests
{
    [Fact]
    public void GivenAddCarcassMongoDbSession_WhenNoLifetimeSpecified_ThenShouldRegisterScoped()
    {
        // Arrange
        ServiceCollection services = new();

        // Act
        services.AddCarcassMongoDbSession();

        // Assert
        ServiceDescriptor descriptor = services.Single(d => d.ServiceType == typeof(IMongoDbSession));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public async Task GivenInvalidObjectId_WhenGetById_ThenShouldThrowArgumentException()
    {
        // Arrange
        MongoDbSession session = CreateSession();

        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(() => session.GetByIdAsync<TestDocument>("invalid-object-id"));
    }

    [Fact]
    public async Task GivenInvalidObjectId_WhenDelete_ThenShouldThrowArgumentException()
    {
        // Arrange
        MongoDbSession session = CreateSession();

        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(() => session.DeleteAsync<TestDocument>("invalid-object-id"));
    }

    [Fact]
    public void GivenNewSession_WhenInspectingTransactionState_ThenShouldBeInactive()
    {
        // Arrange
        MongoDbSession session = CreateSession();

        // Act & Assert
        session.HasActiveTransaction.ShouldBeFalse();
        session.TransactionId.ShouldBeNull();
    }

    [Fact]
    public async Task GivenNoActiveTransaction_WhenCommitOrRollback_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        MongoDbSession session = CreateSession();

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => session.CommitTransactionAsync());
        await Should.ThrowAsync<InvalidOperationException>(() => session.RollbackTransactionAsync());
    }

    [Fact]
    public void GivenMultipleSessions_WhenConstructed_ThenSerializerRegistrationShouldBeIdempotent()
    {
        // Act & Assert
        Should.NotThrow(() =>
        {
            CreateSession();
            CreateSession();
        });
    }

    private static MongoDbSession CreateSession()
    {
        MongoClient client = new("mongodb://localhost:27017");
        return new MongoDbSession(client, client.GetDatabase("carcass_tests"));
    }

    private sealed class TestDocument : IIdentifiableDocument
    {
        public ObjectId Id { get; set; }
    }
}