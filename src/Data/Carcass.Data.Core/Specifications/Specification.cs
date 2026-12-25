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

using System.Linq.Expressions;
using Carcass.Core;
using Carcass.Data.Core.Specifications.Abstracts;

namespace Carcass.Data.Core.Specifications;

/// <summary>
///     Builds a query specification fluently.
/// </summary>
/// <typeparam name="T">The queried entity type.</typeparam>
public sealed class Specification<T> : ISpecification<T>
{
    private readonly List<Expression<Func<T, object?>>> _includes = [];

    /// <summary>
    ///     Gets the optional filter criteria.
    /// </summary>
    public Expression<Func<T, bool>>? Criteria { get; private set; }

    /// <summary>
    ///     Gets navigation properties to include.
    /// </summary>
    public IReadOnlyCollection<Expression<Func<T, object?>>> Includes => _includes.AsReadOnly();

    /// <summary>
    ///     Gets the optional ascending ordering expression.
    /// </summary>
    public Expression<Func<T, object?>>? OrderBy { get; private set; }

    /// <summary>
    ///     Gets the optional descending ordering expression.
    /// </summary>
    public Expression<Func<T, object?>>? OrderByDescending { get; private set; }

    /// <summary>
    ///     Gets the optional number of records to skip.
    /// </summary>
    public int? Skip { get; private set; }

    /// <summary>
    ///     Gets the optional number of records to take.
    /// </summary>
    public int? Take { get; private set; }

    /// <summary>
    ///     Sets the filter criteria.
    /// </summary>
    /// <param name="criteria">The filter expression.</param>
    /// <returns>The same specification.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="criteria" /> is null.</exception>
    public Specification<T> Where(Expression<Func<T, bool>> criteria)
    {
        ArgumentVerifier.NotNull(criteria, nameof(criteria));

        Criteria = criteria;
        return this;
    }

    /// <summary>
    ///     Adds a navigation property include.
    /// </summary>
    /// <param name="include">The include expression.</param>
    /// <returns>The same specification.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="include" /> is null.</exception>
    public Specification<T> Include(Expression<Func<T, object?>> include)
    {
        ArgumentVerifier.NotNull(include, nameof(include));

        _includes.Add(include);
        return this;
    }

    /// <summary>
    ///     Sets ascending ordering.
    /// </summary>
    /// <param name="orderBy">The ordering expression.</param>
    /// <returns>The same specification.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="orderBy" /> is null.</exception>
    public Specification<T> OrderByAscending(Expression<Func<T, object?>> orderBy)
    {
        ArgumentVerifier.NotNull(orderBy, nameof(orderBy));

        OrderBy = orderBy;
        OrderByDescending = null;
        return this;
    }

    /// <summary>
    ///     Sets descending ordering.
    /// </summary>
    /// <param name="orderByDescending">The ordering expression.</param>
    /// <returns>The same specification.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="orderByDescending" /> is null.</exception>
    public Specification<T> OrderByDesc(Expression<Func<T, object?>> orderByDescending)
    {
        ArgumentVerifier.NotNull(orderByDescending, nameof(orderByDescending));

        OrderByDescending = orderByDescending;
        OrderBy = null;
        return this;
    }

    /// <summary>
    ///     Sets pagination.
    /// </summary>
    /// <param name="skip">The number of records to skip.</param>
    /// <param name="take">The number of records to take.</param>
    /// <returns>The same specification.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when skip or take is negative.</exception>
    public Specification<T> Page(int skip, int take)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegative(take);

        Skip = skip;
        Take = take;
        return this;
    }
}