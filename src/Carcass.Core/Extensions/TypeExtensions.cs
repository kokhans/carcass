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

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for inspecting types.
/// </summary>
public static class TypeExtensions
{
    /// <summary>
    ///     Determines whether the type is a nullable value type.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is <see cref="Nullable{T}" />; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsNullable(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return Nullable.GetUnderlyingType(type) is not null;
    }

    /// <summary>
    ///     Returns the default value for the type.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The default value for value types; otherwise, <c>null</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static object? GetDefaultValue(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    /// <summary>
    ///     Determines whether the type is a numeric type, including nullable numeric types.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is numeric; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsNumeric(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        Type candidate = Nullable.GetUnderlyingType(type) ?? type;
        return Type.GetTypeCode(candidate) is
            TypeCode.Byte or
            TypeCode.SByte or
            TypeCode.Int16 or
            TypeCode.UInt16 or
            TypeCode.Int32 or
            TypeCode.UInt32 or
            TypeCode.Int64 or
            TypeCode.UInt64 or
            TypeCode.Single or
            TypeCode.Double or
            TypeCode.Decimal;
    }

    /// <summary>
    ///     Determines whether the type is assignable to the specified type.
    /// </summary>
    /// <typeparam name="T">The target type.</typeparam>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is assignable to <typeparamref name="T" />; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool Implements<T>(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return typeof(T).IsAssignableFrom(type);
    }

    /// <summary>
    ///     Returns a readable name for the type, including generic arguments and nullable markers.
    /// </summary>
    /// <param name="type">The type to format.</param>
    /// <returns>The readable type name.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static string GetFriendlyName(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (type.IsArray)
            return $"{type.GetElementType()!.GetFriendlyName()}[]";

        Type? underlyingNullableType = Nullable.GetUnderlyingType(type);
        if (underlyingNullableType is not null)
            return $"{underlyingNullableType.GetFriendlyName()}?";

        if (!type.IsGenericType)
            return type.Name;

        string name = type.Name;
        int genericMarkerIndex = name.IndexOf('`', StringComparison.Ordinal);
        if (genericMarkerIndex >= 0)
            name = name[..genericMarkerIndex];

        IEnumerable<string> argumentNames = type
            .GetGenericArguments()
            .Select(argument => argument.GetFriendlyName());

        return $"{name}<{string.Join(", ", argumentNames)}>";
    }
}