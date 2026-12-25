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

using Carcass.Core;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.Core.Tenancy.Abstracts;
using Carcass.Data.MongoDb.Options;
using Carcass.Data.MongoDb.Sessions;
using Carcass.Data.MongoDb.Tenancy.Abstracts;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.Tenancy;

/// <summary>
///     Creates MongoDB sessions for tenant databases or collection prefixes.
/// </summary>
public sealed class MongoDbTenantSessionFactory : IMongoDbTenantSessionFactory
{
    private readonly ITenantDataOptionsProvider _tenantDataOptionsProvider;
    private readonly Func<string, MongoClient> _mongoClientFactory;
    private readonly string? _defaultDatabaseName;
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly IUserIdAccessor? _userIdAccessor;
    private readonly TimeProvider? _timeProvider;

    /// <summary>
    ///     Creates a MongoDB tenant session factory.
    /// </summary>
    /// <param name="tenantDataOptionsProvider">The tenant data options provider.</param>
    /// <param name="mongoClientFactory">The optional factory that creates a MongoClient from a connection string.</param>
    /// <param name="defaultDatabaseName">The optional default database name.</param>
    /// <param name="tenantIdAccessor">The optional ambient tenant identifier accessor.</param>
    /// <param name="userIdAccessor">The optional user identifier accessor.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    public MongoDbTenantSessionFactory(
        ITenantDataOptionsProvider tenantDataOptionsProvider,
        Func<string, MongoClient>? mongoClientFactory = null,
        string? defaultDatabaseName = null,
        ITenantIdAccessor? tenantIdAccessor = null,
        IUserIdAccessor? userIdAccessor = null,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentVerifier.NotNull(tenantDataOptionsProvider, nameof(tenantDataOptionsProvider));

        _tenantDataOptionsProvider = tenantDataOptionsProvider;
        _mongoClientFactory = mongoClientFactory ?? (connectionString => new MongoClient(connectionString));
        _defaultDatabaseName = defaultDatabaseName;
        _tenantIdAccessor = tenantIdAccessor;
        _userIdAccessor = userIdAccessor;
        _timeProvider = timeProvider;
    }

    /// <summary>
    ///     Creates a session for the specified tenant data options.
    /// </summary>
    /// <param name="options">The tenant data options.</param>
    /// <returns>The MongoDB session.</returns>
    /// <exception cref="NotSupportedException">Thrown for schema-per-tenant isolation.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no database name is available.</exception>
    public MongoDbSession CreateSession(TenantDataOptions options)
    {
        ArgumentVerifier.NotNull(options, nameof(options));
        options.Validate();

        if (options.IsolationMode == TenantIsolationMode.SchemaPerTenant)
            throw new NotSupportedException("MongoDB does not support schema-per-tenant isolation. Use database-per-tenant or collection prefixes.");

        string? connectionString = options.ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException($"Connection string is required for tenant '{options.TenantId}'.");

        MongoClient mongoClient = _mongoClientFactory(connectionString);
        string databaseName = options.IsolationMode == TenantIsolationMode.DatabasePerTenant
            ? options.DatabaseName ?? throw new InvalidOperationException("Database name is required for database-per-tenant isolation.")
            : options.DatabaseName ?? _defaultDatabaseName
              ?? throw new InvalidOperationException("A database name is required for shared MongoDB isolation.");
        IMongoDatabase database = mongoClient.GetDatabase(databaseName);
        return new MongoDbSession(
            mongoClient,
            database,
            new MongoDbSessionOptions
            {
                CollectionPrefix = options.CollectionPrefix,
                TenantIdAccessor = _tenantIdAccessor,
                UserIdAccessor = _userIdAccessor,
                TimeProvider = _timeProvider
            }
        );
    }

    /// <summary>
    ///     Creates a session for the specified tenant identifier.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns>The MongoDB session.</returns>
    public MongoDbSession CreateSession(string tenantId)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new ArgumentException("Tenant identifier cannot be empty.", nameof(tenantId));

        return CreateSession(_tenantDataOptionsProvider.Get(tenantId));
    }

    /// <summary>
    ///     Creates a session for the current ambient tenant.
    /// </summary>
    /// <returns>The MongoDB session.</returns>
    public MongoDbSession CreateSessionForCurrentTenant() =>
        CreateSession(_tenantDataOptionsProvider.GetCurrent());
}