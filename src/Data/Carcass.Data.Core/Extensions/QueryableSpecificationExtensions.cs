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
using Carcass.Data.Core.Specifications.Abstracts;

namespace Carcass.Data.Core.Extensions;

/// <summary>
///     Applies query specifications to queryables.
/// </summary>
public static class QueryableSpecificationExtensions
{
    /// <summary>
    ///     Applies the specification to the queryable.
    /// </summary>
    /// <typeparam name="T">The queried entity type.</typeparam>
    /// <param name="query">The source query.</param>
    /// <param name="specification">The specification to apply.</param>
    /// <returns>The composed query.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    public static IQueryable<T> ApplySpecification<T>(
        this IQueryable<T> query,
        ISpecification<T> specification
    )
    {
        ArgumentVerifier.NotNull(query, nameof(query));
        ArgumentVerifier.NotNull(specification, nameof(specification));

        IQueryable<T> result = query;
        if (specification.Criteria is not null)
            result = result.Where(specification.Criteria);
        if (specification.OrderBy is not null)
            result = result.OrderBy(specification.OrderBy);
        else if (specification.OrderByDescending is not null)
            result = result.OrderByDescending(specification.OrderByDescending);
        if (specification.Skip is not null)
            result = result.Skip(specification.Skip.Value);
        if (specification.Take is not null)
            result = result.Take(specification.Take.Value);
        return result;
    }
}