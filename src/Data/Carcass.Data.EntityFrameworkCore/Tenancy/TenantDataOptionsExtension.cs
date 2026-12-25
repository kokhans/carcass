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
using Carcass.Data.Core.Tenancy;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.Data.EntityFrameworkCore.Tenancy;

/// <summary>
///     Carries tenant data options on Entity Framework Core context options.
/// </summary>
public sealed class TenantDataOptionsExtension : IDbContextOptionsExtension
{
    private DbContextOptionsExtensionInfo? _info;

    /// <summary>
    ///     Creates the tenant data options extension.
    /// </summary>
    /// <param name="options">The tenant data options.</param>
    public TenantDataOptionsExtension(TenantDataOptions options)
    {
        ArgumentVerifier.NotNull(options, nameof(options));
        options.Validate();
        Options = options;
    }

    /// <summary>
    ///     Gets the tenant data options.
    /// </summary>
    public TenantDataOptions Options { get; }

    /// <inheritdoc />
    public DbContextOptionsExtensionInfo Info => _info ??= new TenantDataOptionsExtensionInfo(this);

    /// <inheritdoc />
    public void ApplyServices(IServiceCollection services)
    {
    }

    /// <inheritdoc />
    public void Validate(IDbContextOptions options)
    {
    }

    private sealed class TenantDataOptionsExtensionInfo(TenantDataOptionsExtension extension)
        : DbContextOptionsExtensionInfo(extension)
    {
        private readonly TenantDataOptionsExtension _extension = extension;

        public override bool IsDatabaseProvider => false;

        public override string LogFragment =>
            $"TenantId={_extension.Options.TenantId}, IsolationMode={_extension.Options.IsolationMode}";

        public override int GetServiceProviderHashCode() => HashCode.Combine(
            _extension.Options.TenantId,
            _extension.Options.IsolationMode,
            _extension.Options.DatabaseName,
            _extension.Options.SchemaName
        );

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) =>
            other is TenantDataOptionsExtensionInfo otherInfo &&
            string.Equals(_extension.Options.TenantId, otherInfo._extension.Options.TenantId, StringComparison.Ordinal) &&
            _extension.Options.IsolationMode == otherInfo._extension.Options.IsolationMode &&
            string.Equals(_extension.Options.DatabaseName, otherInfo._extension.Options.DatabaseName, StringComparison.Ordinal) &&
            string.Equals(_extension.Options.SchemaName, otherInfo._extension.Options.SchemaName, StringComparison.Ordinal);

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
        {
            debugInfo["Tenant:TenantId"] = _extension.Options.TenantId;
            debugInfo["Tenant:IsolationMode"] = _extension.Options.IsolationMode.ToString();
            debugInfo["Tenant:DatabaseName"] = _extension.Options.DatabaseName ?? string.Empty;
            debugInfo["Tenant:SchemaName"] = _extension.Options.SchemaName ?? string.Empty;
        }
    }
}