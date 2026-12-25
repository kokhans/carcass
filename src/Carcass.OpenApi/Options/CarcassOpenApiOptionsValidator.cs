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

namespace Carcass.OpenApi.Options;

/// <summary>
///     Validates <see cref="CarcassOpenApiOptions" />.
/// </summary>
public sealed class CarcassOpenApiOptionsValidator : IValidateOptions<CarcassOpenApiOptions>
{
    /// <summary>
    ///     Validates the specified OpenAPI options.
    /// </summary>
    /// <param name="name">The options name.</param>
    /// <param name="options">The options value.</param>
    /// <returns>The validation result.</returns>
    public ValidateOptionsResult Validate(string? name, CarcassOpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];
        ValidateCommon(options, failures);
        foreach (CarcassOpenApiDocumentOptions document in options.Documents)
        {
            if (string.IsNullOrWhiteSpace(document.Name))
                failures.Add("Document name cannot be empty.");
            if (string.IsNullOrWhiteSpace(document.Title))
                failures.Add($"Document title for '{document.Name}' cannot be empty.");
            if (string.IsNullOrWhiteSpace(document.Version))
                failures.Add($"Document version for '{document.Name}' cannot be empty.");
        }

        string[] duplicateDocuments = options.Documents
            .Where(document => !string.IsNullOrWhiteSpace(document.Name))
            .GroupBy(document => document.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateDocuments.Length > 0)
            failures.Add($"Duplicate document names: {string.Join(", ", duplicateDocuments)}.");

        if (options.Ui.Route is null || !options.Ui.Route.StartsWith('/'))
            failures.Add("UI route must start with '/'.");
        else if (string.IsNullOrWhiteSpace(options.Ui.Route))
            failures.Add("UI route cannot be empty.");
        if (string.IsNullOrWhiteSpace(options.Ui.Title))
            failures.Add("UI title cannot be empty.");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    /// <summary>
    ///     Validates options and throws when validation fails.
    /// </summary>
    /// <param name="options">The options to validate.</param>
    /// <exception cref="InvalidOperationException">Thrown when options are invalid.</exception>
    public static void ValidateOrThrow(CarcassOpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ValidateOptionsResult result = new CarcassOpenApiOptionsValidator().Validate(Microsoft.Extensions.Options.Options.DefaultName, options);
        if (result.Failed)
            throw new InvalidOperationException(
                $"Carcass OpenAPI configuration is invalid: {string.Join(" ", result.Failures)}"
            );
    }

    private static void ValidateCommon(CarcassOpenApiOptions options, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(options.DocumentName))
            failures.Add("Document name cannot be empty.");
        if (string.IsNullOrWhiteSpace(options.Title))
            failures.Add("Document title cannot be empty.");
        if (string.IsNullOrWhiteSpace(options.Version))
            failures.Add("Document version cannot be empty.");
        if (string.IsNullOrWhiteSpace(options.RoutePrefix) || !options.RoutePrefix.StartsWith('/'))
            failures.Add("Route prefix must start with '/'.");
        if (string.IsNullOrWhiteSpace(options.BearerSchemeName))
            failures.Add("Bearer scheme name cannot be empty.");
        if (string.IsNullOrWhiteSpace(options.TenantHeaderName))
            failures.Add("Tenant header name cannot be empty.");
        if (string.IsNullOrWhiteSpace(options.CorrelationHeaderName))
            failures.Add("Correlation header name cannot be empty.");
    }
}