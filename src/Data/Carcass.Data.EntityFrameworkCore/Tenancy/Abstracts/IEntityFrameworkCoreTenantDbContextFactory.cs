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

using Carcass.Data.Core.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Carcass.Data.EntityFrameworkCore.Tenancy.Abstracts;

/// <summary>
///     Creates Entity Framework Core contexts configured for a tenant.
/// </summary>
/// <typeparam name="TDbContext">The DbContext type.</typeparam>
public interface IEntityFrameworkCoreTenantDbContextFactory<out TDbContext> where TDbContext : DbContext
{
    /// <summary>
    ///     Creates a context for the specified tenant data options.
    /// </summary>
    /// <param name="options">The tenant data options.</param>
    /// <returns>The tenant context.</returns>
    TDbContext CreateDbContext(TenantDataOptions options);

    /// <summary>
    ///     Creates a context for the specified tenant identifier.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns>The tenant context.</returns>
    TDbContext CreateDbContext(string tenantId);

    /// <summary>
    ///     Creates a context for the current ambient tenant.
    /// </summary>
    /// <returns>The tenant context.</returns>
    TDbContext CreateDbContextForCurrentTenant();
}