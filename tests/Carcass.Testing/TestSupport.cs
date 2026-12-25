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

namespace Carcass.Testing;

public sealed class TestTenant : ITenant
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

public sealed class StaticTenantIdAccessor(string? tenantId) : ITenantIdAccessor
{
    public string? TenantId { get; set; } = tenantId;

    public string? TryGetTenantId() => TenantId;
}

public sealed class StaticUserIdAccessor(string? userId) : IUserIdAccessor
{
    public string? TryGetUserId() => userId;
}

public sealed class StaticCorrelationIdAccessor(string? correlationId) : ICorrelationIdAccessor
{
    public string? TryGetCorrelationId() => correlationId;
}

public sealed class FixedTestTimeProvider : TimeProvider
{
    public FixedTestTimeProvider(DateTimeOffset utcNow)
        : this(utcNow.ToString("O", CultureInfo.InvariantCulture))
    {
        UtcNow = utcNow;
    }

    public FixedTestTimeProvider(string utcNow)
    {
        UtcNow = DateTimeOffset.Parse(utcNow, CultureInfo.InvariantCulture);
    }

    public DateTimeOffset UtcNow { get; set; }

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
