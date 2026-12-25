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

using Microsoft.Extensions.Options;

namespace Carcass.Http.Options;

/// <summary>
///     Validates <see cref="CarcassHttpOptions" />.
/// </summary>
public sealed class CarcassHttpOptionsValidator : IValidateOptions<CarcassHttpOptions>
{
    /// <summary>
    ///     Validates the specified HTTP pipeline options.
    /// </summary>
    /// <param name="name">The options name.</param>
    /// <param name="options">The options value.</param>
    /// <returns>The validation result.</returns>
    public ValidateOptionsResult Validate(string? name, CarcassHttpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];
        if (string.IsNullOrWhiteSpace(options.CorrelationHeaderName))
            failures.Add("Correlation header name cannot be empty.");
        if (options.MaxCorrelationIdLength <= 0)
            failures.Add("Maximum correlation identifier length must be positive.");
        if (options.RateLimitPermitLimit <= 0)
            failures.Add("Rate limit permit limit must be positive.");
        if (options.RateLimitWindowSeconds <= 0)
            failures.Add("Rate limit window must be positive.");
        if (string.IsNullOrWhiteSpace(options.HealthCheckPath) || !options.HealthCheckPath.StartsWith('/'))
            failures.Add("Health check path must start with '/'.");
        if (options.StrictTransportSecurityMaxAgeSeconds < 0)
            failures.Add("HSTS max age cannot be negative.");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    /// <summary>
    ///     Validates options and throws when validation fails.
    /// </summary>
    /// <param name="options">The options to validate.</param>
    /// <exception cref="InvalidOperationException">Thrown when options are invalid.</exception>
    public static void ValidateOrThrow(CarcassHttpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ValidateOptionsResult result = new CarcassHttpOptionsValidator().Validate(Microsoft.Extensions.Options.Options.DefaultName, options);
        if (result.Failed)
            throw new InvalidOperationException(
                $"Carcass HTTP configuration is invalid: {string.Join(" ", result.Failures)}"
            );
    }
}