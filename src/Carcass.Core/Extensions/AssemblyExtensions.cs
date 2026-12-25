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

using System.Reflection;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for assemblies.
/// </summary>
public static class AssemblyExtensions
{
    /// <summary>
    ///     Returns all loadable types from the assembly, ignoring types that fail to load.
    /// </summary>
    /// <param name="assembly">The assembly to inspect.</param>
    /// <returns>The loadable types.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="assembly" /> is null.</exception>
    public static IReadOnlyList<Type> GetTypesSafely(this Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        try
        {
            return assembly.GetTypes().AsReadOnly();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>().ToList().AsReadOnly();
        }
    }

    /// <summary>
    ///     Returns the first assembly-level custom attribute of the specified type.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="assembly">The assembly to inspect.</param>
    /// <returns>The attribute when found; otherwise, <c>null</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="assembly" /> is null.</exception>
    public static TAttribute? GetAttribute<TAttribute>(this Assembly assembly) where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return assembly.GetCustomAttributes(typeof(TAttribute), false).OfType<TAttribute>().FirstOrDefault();
    }

    /// <summary>
    ///     Returns all assembly-level custom attributes of the specified type.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="assembly">The assembly to inspect.</param>
    /// <returns>The matching attributes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="assembly" /> is null.</exception>
    public static IReadOnlyList<TAttribute> GetAttributes<TAttribute>(this Assembly assembly) where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return assembly.GetCustomAttributes(typeof(TAttribute), false).OfType<TAttribute>().ToList().AsReadOnly();
    }

    /// <summary>
    ///     Returns the assembly version string.
    /// </summary>
    /// <param name="assembly">The assembly to inspect.</param>
    /// <returns>The version string, or an empty string when no version is defined.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="assembly" /> is null.</exception>
    public static string GetVersionString(this Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return assembly.GetName().Version?.ToString() ?? string.Empty;
    }
}