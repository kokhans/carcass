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

using System.Collections.ObjectModel;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for URI inspection and query string manipulation.
/// </summary>
public static class UriExtensions
{
    /// <summary>
    ///     Determines whether the URI uses HTTP or HTTPS.
    /// </summary>
    /// <param name="uri">The URI to inspect.</param>
    /// <returns><c>true</c> when the scheme is HTTP or HTTPS; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="uri" /> is null.</exception>
    public static bool IsWebUri(this Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        return string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Returns the URI query string without the leading question mark.
    /// </summary>
    /// <param name="uri">The URI to inspect.</param>
    /// <returns>The query string without the leading question mark.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="uri" /> is null.</exception>
    public static string GetQueryString(this Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        return uri.Query.TrimStart('?');
    }

    /// <summary>
    ///     Parses URI query parameters into a read-only dictionary.
    /// </summary>
    /// <param name="uri">The URI to inspect.</param>
    /// <returns>The parsed query parameters using case-insensitive keys.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="uri" /> is null.</exception>
    public static IReadOnlyDictionary<string, string> GetQueryParameters(this Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        Dictionary<string, string> parameters = new(StringComparer.OrdinalIgnoreCase);
        string query = uri.GetQueryString();
        if (query.Length == 0)
            return new ReadOnlyDictionary<string, string>(parameters);

        foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int separatorIndex = pair.IndexOf('=');
            string rawKey = separatorIndex < 0 ? pair : pair[..separatorIndex];
            string rawValue = separatorIndex < 0 ? string.Empty : pair[(separatorIndex + 1)..];
            string key = Uri.UnescapeDataString(rawKey.Replace('+', ' '));
            string value = Uri.UnescapeDataString(rawValue.Replace('+', ' '));
            parameters[key] = value;
        }

        return new ReadOnlyDictionary<string, string>(parameters);
    }

    /// <summary>
    ///     Adds or updates a query parameter in the URI.
    /// </summary>
    /// <param name="uri">The URI to update.</param>
    /// <param name="key">The query parameter name.</param>
    /// <param name="value">The query parameter value.</param>
    /// <returns>A URI containing the updated query parameter.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="uri" /> or <paramref name="key" /> is null.
    /// </exception>
    public static Uri AddQueryParameter(this Uri uri, string key, string? value)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(key);

        Dictionary<string, string> parameters = new(uri.GetQueryParameters(), StringComparer.OrdinalIgnoreCase)
        {
            [key] = value ?? string.Empty
        };

        return uri.WithQueryParameters(parameters);
    }

    /// <summary>
    ///     Removes a query parameter from the URI.
    /// </summary>
    /// <param name="uri">The URI to update.</param>
    /// <param name="key">The query parameter name to remove.</param>
    /// <returns>A URI without the query parameter.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="uri" /> or <paramref name="key" /> is null.
    /// </exception>
    public static Uri RemoveQueryParameter(this Uri uri, string key)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(key);

        Dictionary<string, string> parameters = new(uri.GetQueryParameters(), StringComparer.OrdinalIgnoreCase);
        if (!parameters.Remove(key))
            return uri;

        return uri.WithQueryParameters(parameters);
    }

    /// <summary>
    ///     Returns the file name portion of the URI path.
    /// </summary>
    /// <param name="uri">The URI to inspect.</param>
    /// <returns>The file name, or an empty string when the path has no file name.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="uri" /> is null.</exception>
    public static string GetFileName(this Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        return Path.GetFileName(uri.LocalPath);
    }

    private static Uri WithQueryParameters(this Uri uri, IEnumerable<KeyValuePair<string, string>> parameters)
    {
        string query = string.Join(
            '&',
            parameters.Select(pair =>
                $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"
            )
        );

        UriBuilder builder = new(uri) {Query = query};
        return builder.Uri;
    }
}