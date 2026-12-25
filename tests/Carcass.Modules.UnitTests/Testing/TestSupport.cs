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

using System.Globalization;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace Carcass.Modules.UnitTests.Testing;

internal sealed class TestTenant : ITenant
{
    public TestTenant(string id, bool isActive = true, string? name = null)
    {
        Id = id;
        Name = name ?? id;
        IsActive = isActive;
        Metadata = new Dictionary<string, object?>(StringComparer.Ordinal);
    }

    public string Id { get; }

    public string Name { get; }

    public bool IsActive { get; }

    public IReadOnlyDictionary<string, object?> Metadata { get; }
}

internal sealed class StaticTenantIdAccessor(string? tenantId) : ITenantIdAccessor
{
    public string? TenantId { get; set; } = tenantId;

    public string? TryGetTenantId() => TenantId;
}

internal sealed class StaticUserIdAccessor(string? userId) : IUserIdAccessor
{
    public string? TryGetUserId() => userId;
}

internal sealed class StaticCorrelationIdAccessor(string? correlationId) : ICorrelationIdAccessor
{
    public string? TryGetCorrelationId() => correlationId;
}

internal sealed class FixedTestTimeProvider(string utcNow) : TimeProvider
{
    public FixedTestTimeProvider(DateTimeOffset utcNow)
        : this(utcNow.ToString("O", CultureInfo.InvariantCulture))
    {
        UtcNow = utcNow;
    }

    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.Parse(utcNow, CultureInfo.InvariantCulture);

    public override DateTimeOffset GetUtcNow() => UtcNow;
}

internal static class TestData
{
    public static SqliteConnection CreateSqliteConnection()
    {
        SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        return connection;
    }

    public static IConfiguration CreateConfiguration(IEnumerable<KeyValuePair<string, string?>> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    public static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values) =>
        CreateConfiguration(values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)));
}