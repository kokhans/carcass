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

namespace Carcass.Data.Core.Tenancy;

/// <summary>
///     Describes tenant-specific data storage settings.
/// </summary>
public sealed class TenantDataOptions
{
    /// <summary>
    ///     Gets or sets the tenant identifier.
    /// </summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the isolation mode.
    /// </summary>
    public TenantIsolationMode IsolationMode { get; set; } = TenantIsolationMode.SharedDatabase;

    /// <summary>
    ///     Gets or sets the database connection string.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    ///     Gets or sets the database name.
    /// </summary>
    public string? DatabaseName { get; set; }

    /// <summary>
    ///     Gets or sets the database schema name.
    /// </summary>
    public string? SchemaName { get; set; }

    /// <summary>
    ///     Gets or sets the collection prefix used by document databases.
    /// </summary>
    public string? CollectionPrefix { get; set; }

    /// <summary>
    ///     Validates the tenant data options.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when required options are missing or invalid.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(TenantId))
            throw new ArgumentException("Tenant identifier cannot be empty.", nameof(TenantId));
        if (string.IsNullOrWhiteSpace(ConnectionString))
            throw new ArgumentException($"Connection string is required for tenant '{TenantId}'.", nameof(ConnectionString));
        if (!Enum.IsDefined(IsolationMode))
            throw new ArgumentException($"Isolation mode '{IsolationMode}' is invalid.", nameof(IsolationMode));

        switch (IsolationMode)
        {
            case TenantIsolationMode.DatabasePerTenant when string.IsNullOrWhiteSpace(DatabaseName):
                throw new ArgumentException($"Database name is required for tenant '{TenantId}'.", nameof(DatabaseName));
            case TenantIsolationMode.SchemaPerTenant when string.IsNullOrWhiteSpace(SchemaName):
                throw new ArgumentException($"Schema name is required for tenant '{TenantId}'.", nameof(SchemaName));
        }

        if (CollectionPrefix is not null && string.IsNullOrWhiteSpace(CollectionPrefix))
            throw new ArgumentException("Collection prefix cannot be white space.", nameof(CollectionPrefix));
    }

    /// <summary>
    ///     Creates validated tenant data options.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="isolationMode">The isolation mode.</param>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="databaseName">The optional database name.</param>
    /// <param name="schemaName">The optional schema name.</param>
    /// <param name="collectionPrefix">The optional collection prefix.</param>
    /// <returns>The validated options.</returns>
    /// <exception cref="ArgumentException">Thrown when options are invalid.</exception>
    public static TenantDataOptions Create(
        string tenantId,
        TenantIsolationMode isolationMode,
        string connectionString,
        string? databaseName = null,
        string? schemaName = null,
        string? collectionPrefix = null
    )
    {
        ArgumentVerifier.NotNull(tenantId, nameof(tenantId));
        ArgumentVerifier.NotNull(connectionString, nameof(connectionString));

        TenantDataOptions options = new()
        {
            TenantId = tenantId,
            IsolationMode = isolationMode,
            ConnectionString = connectionString,
            DatabaseName = databaseName,
            SchemaName = schemaName,
            CollectionPrefix = collectionPrefix
        };
        options.Validate();
        return options;
    }
}