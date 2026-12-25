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
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;

namespace Carcass.Multitenancy.Core.Extensions;

/// <summary>
///     Runs background work in an explicit tenant scope.
/// </summary>
public static class TenantScopeFactoryExtensions
{
    /// <summary>
    ///     Runs asynchronous background work in the specified tenant scope.
    /// </summary>
    /// <typeparam name="TTenant">The tenant type.</typeparam>
    /// <param name="scopeFactory">The tenant scope factory.</param>
    /// <param name="tenant">The tenant for the scope.</param>
    /// <param name="action">The background work to run.</param>
    /// <param name="cancellationToken">The cancellation token checked before the work starts.</param>
    /// <returns>A task that completes when the background work finishes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="OperationCanceledException">Thrown when cancellation is requested before the work starts.</exception>
    public static async Task RunAsync<TTenant>(
        this ITenantScopeFactory<TTenant> scopeFactory,
        TTenant tenant,
        Func<Task> action,
        CancellationToken cancellationToken = default
    ) where TTenant : class, ITenant
    {
        ArgumentVerifier.NotNull(scopeFactory, nameof(scopeFactory));
        ArgumentVerifier.NotNull(tenant, nameof(tenant));
        ArgumentVerifier.NotNull(action, nameof(action));
        cancellationToken.ThrowIfCancellationRequested();

        using ITenantScope scope = scopeFactory.BeginScope(tenant);
        await action().ConfigureAwait(false);
    }

    /// <summary>
    ///     Runs asynchronous background work in the specified tenant scope and returns its result.
    /// </summary>
    /// <typeparam name="TTenant">The tenant type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="scopeFactory">The tenant scope factory.</param>
    /// <param name="tenant">The tenant for the scope.</param>
    /// <param name="action">The background work to run.</param>
    /// <param name="cancellationToken">The cancellation token checked before the work starts.</param>
    /// <returns>A task containing the background work result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="OperationCanceledException">Thrown when cancellation is requested before the work starts.</exception>
    public static async Task<TResult> RunAsync<TTenant, TResult>(
        this ITenantScopeFactory<TTenant> scopeFactory,
        TTenant tenant,
        Func<Task<TResult>> action,
        CancellationToken cancellationToken = default
    ) where TTenant : class, ITenant
    {
        ArgumentVerifier.NotNull(scopeFactory, nameof(scopeFactory));
        ArgumentVerifier.NotNull(tenant, nameof(tenant));
        ArgumentVerifier.NotNull(action, nameof(action));
        cancellationToken.ThrowIfCancellationRequested();

        using ITenantScope scope = scopeFactory.BeginScope(tenant);
        return await action().ConfigureAwait(false);
    }
}