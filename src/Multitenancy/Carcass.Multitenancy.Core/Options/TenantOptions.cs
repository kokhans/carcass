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

using System.ComponentModel.DataAnnotations;
using Carcass.Core;
using Carcass.Multitenancy.Core.Options.Abstracts;

namespace Carcass.Multitenancy.Core.Options;

/// <summary>
///     Resolves and validates tenant options through a factory.
/// </summary>
/// <typeparam name="TOptions">The options type.</typeparam>
public sealed class TenantOptions<TOptions> : ITenantOptions<TOptions> where TOptions : class
{
    private readonly Func<string, TOptions> _optionsFactory;

    /// <summary>
    ///     Creates tenant options backed by the specified factory.
    /// </summary>
    /// <param name="optionsFactory">The factory that creates options for a tenant.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="optionsFactory" /> is null.</exception>
    public TenantOptions(Func<string, TOptions> optionsFactory)
    {
        ArgumentVerifier.NotNull(optionsFactory, nameof(optionsFactory));

        _optionsFactory = optionsFactory;
    }

    /// <summary>
    ///     Gets the validated options for the specified tenant.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns>The tenant options.</returns>
    /// <exception cref="ArgumentException">Thrown when the tenant identifier is empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the factory returns null or invalid options.</exception>
    public TOptions Get(string tenantId)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new ArgumentException("Tenant identifier cannot be empty.", nameof(tenantId));

        TOptions options = _optionsFactory(tenantId);
        if (options is null)
            throw new InvalidOperationException(
                $"Tenant options '{typeof(TOptions).Name}' for tenant '{tenantId}' could not be created."
            );

        List<ValidationResult> validationResults = [];
        if (!Validator.TryValidateObject(options, new ValidationContext(options), validationResults, true))
        {
            string errors = string.Join(
                "; ",
                validationResults.Select(result => result.ErrorMessage ?? "Invalid value.")
            );

            throw new InvalidOperationException(
                $"Tenant options '{typeof(TOptions).Name}' for tenant '{tenantId}' are invalid: {errors}"
            );
        }

        return options;
    }
}