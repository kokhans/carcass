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

using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;

namespace Carcass.Multitenancy.Core.Accessors.Abstracts;

/// <summary>
///     Provides an abstraction to access the current tenant and related tenant-specific information.
/// </summary>
/// <typeparam name="TTenant">
///     The type representing the tenant, which must implement the <see cref="ITenant" /> interface.
/// </typeparam>
public interface ITenantAccessor<out TTenant> : ITenantIdAccessor
    where TTenant : class, ITenant
{
    // ReSharper disable once UnusedMemberInSuper.Global
    /// <summary>
    ///     Attempts to retrieve the current tenant associated with the context.
    /// </summary>
    /// <returns>
    ///     The tenant of type <typeparamref name="TTenant" /> if available, or null if not found.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if the tenant cannot be accessed or determined.
    /// </exception>
    TTenant? TryGetTenant();
}