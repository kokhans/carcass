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

using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Http.Middlewares;
using Microsoft.AspNetCore.Http;

namespace Carcass.Http.Accessors.CorrelationId;

/// <summary>
///     Reads the correlation identifier from the current HTTP context.
/// </summary>
public sealed class HttpCorrelationIdAccessor(IHttpContextAccessor httpContextAccessor) : ICorrelationIdAccessor
{
    /// <summary>
    ///     Attempts to retrieve the correlation identifier from the current HTTP request.
    /// </summary>
    /// <returns>The correlation identifier, or null when unavailable.</returns>
    public string? TryGetCorrelationId()
    {
        HttpContext? context = httpContextAccessor.HttpContext;
        if (context is null)
            return null;

        if (context.Items.TryGetValue(CorrelationIdMiddleware.HttpContextItemKey, out object? value) &&
            value is string correlationId &&
            !string.IsNullOrWhiteSpace(correlationId))
            return correlationId;

        return context.Request.Headers.TryGetValue(CorrelationIdMiddleware.DefaultHeaderName, out var headerValue) &&
               !string.IsNullOrWhiteSpace(headerValue)
            ? headerValue.ToString()
            : null;
    }
}