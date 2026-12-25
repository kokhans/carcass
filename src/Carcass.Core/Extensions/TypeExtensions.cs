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
///     Provides extension methods for inspecting and constructing types.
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
    ///     Returns the underlying type when the type is nullable; otherwise, returns the type.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The underlying non-nullable type or the original type.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static Type UnwrapNullable(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return Nullable.GetUnderlyingType(type) ?? type;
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

        Type candidate = type.UnwrapNullable();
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
    ///     Determines whether the type is a string type.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is <see cref="string" />; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsString(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type == typeof(string);
    }

    /// <summary>
    ///     Determines whether the type is a Boolean type, including nullable Boolean.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is Boolean; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsBoolean(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.UnwrapNullable() == typeof(bool);
    }

    /// <summary>
    ///     Determines whether the type is an integral numeric type, including nullable integrals.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is integral; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsInteger(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return Type.GetTypeCode(type.UnwrapNullable()) is
            TypeCode.Byte or
            TypeCode.SByte or
            TypeCode.Int16 or
            TypeCode.UInt16 or
            TypeCode.Int32 or
            TypeCode.UInt32 or
            TypeCode.Int64 or
            TypeCode.UInt64;
    }

    /// <summary>
    ///     Determines whether the type is a floating-point type, including nullable floating-point types.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is floating-point; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsFloatingPoint(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return Type.GetTypeCode(type.UnwrapNullable()) is TypeCode.Single or TypeCode.Double or TypeCode.Decimal;
    }

    /// <summary>
    ///     Determines whether the type represents date or time data.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is a date or time type; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsDateTime(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        Type candidate = type.UnwrapNullable();
        return candidate == typeof(DateTime) ||
               candidate == typeof(DateTimeOffset) ||
               candidate == typeof(DateOnly) ||
               candidate == typeof(TimeOnly) ||
               candidate == typeof(TimeSpan);
    }

    /// <summary>
    ///     Determines whether the type is static.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is abstract and sealed; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsStatic(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.IsAbstract && type.IsSealed;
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
    ///     Determines whether the type derives from the specified type, excluding the type itself.
    /// </summary>
    /// <typeparam name="T">The base or interface type.</typeparam>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type derives from <typeparamref name="T" />; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsDerivedFrom<T>(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type != typeof(T) && typeof(T).IsAssignableFrom(type);
    }

    /// <summary>
    ///     Determines whether the type derives from a raw generic type definition.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <param name="genericTypeDefinition">The open generic type definition.</param>
    /// <returns><c>true</c> when the type derives from the generic definition; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="type" /> or <paramref name="genericTypeDefinition" /> is null.
    /// </exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="genericTypeDefinition" /> is not a generic type definition.</exception>
    public static bool IsSubclassOfRawGeneric(this Type type, Type genericTypeDefinition)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(genericTypeDefinition);
        if (!genericTypeDefinition.IsGenericTypeDefinition)
            throw new ArgumentException("The type must be an open generic type definition.", nameof(genericTypeDefinition));

        Type? current = type;
        while (current is not null)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == genericTypeDefinition)
                return true;

            current = current.BaseType;
        }

        return false;
    }

    /// <summary>
    ///     Returns all base types of the type, excluding the type itself.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The base types from nearest to furthest.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static IReadOnlyList<Type> GetAllBaseTypes(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        List<Type> result = [];
        Type? current = type.BaseType;
        while (current is not null)
        {
            result.Add(current);
            current = current.BaseType;
        }

        return result.AsReadOnly();
    }

    /// <summary>
    ///     Returns the element type when the type represents an array or generic enumerable.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The element type when found; otherwise, <c>null</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static Type? GetEnumerableElementType(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (type.IsArray)
            return type.GetElementType();

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            return type.GetGenericArguments()[0];

        foreach (Type implementedInterface in type.GetInterfaces())
        {
            if (implementedInterface.IsGenericType &&
                implementedInterface.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                return implementedInterface.GetGenericArguments()[0];
        }

        return null;
    }

    /// <summary>
    ///     Determines whether the type has an accessible parameterless constructor.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type can be default-constructed; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool HasDefaultConstructor(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.IsValueType || type.GetConstructor(Type.EmptyTypes) is not null;
    }

    /// <summary>
    ///     Creates an instance of the type using the parameterless constructor.
    /// </summary>
    /// <param name="type">The type to instantiate.</param>
    /// <returns>The created instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the type cannot be instantiated.</exception>
    public static object CreateInstance(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return Activator.CreateInstance(type) ??
               throw new InvalidOperationException($"The type '{type.FullName}' cannot be instantiated.");
    }

    /// <summary>
    ///     Creates an instance of the type using the specified constructor arguments.
    /// </summary>
    /// <param name="type">The type to instantiate.</param>
    /// <param name="args">The constructor arguments.</param>
    /// <returns>The created instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the type cannot be instantiated.</exception>
    public static object CreateInstance(this Type type, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(args);

        return Activator.CreateInstance(type, args) ??
               throw new InvalidOperationException($"The type '{type.FullName}' cannot be instantiated.");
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

    /// <summary>
    ///     Determines whether the type represents a task.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is a task type; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsTask(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return typeof(Task).IsAssignableFrom(type);
    }

    /// <summary>
    ///     Determines whether the type represents a collection.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type is an array or implements <see cref="IEnumerable{T}" />; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsCollection(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type != typeof(string) && type.GetEnumerableElementType() is not null;
    }

    /// <summary>
    ///     Determines whether the type represents a dictionary.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type implements a generic dictionary interface; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsDictionary(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IDictionary<,>))
            return true;

        foreach (Type implementedInterface in type.GetInterfaces())
        {
            if (implementedInterface.IsGenericType &&
                implementedInterface.GetGenericTypeDefinition() == typeof(IDictionary<,>))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the type is an attribute.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type derives from <see cref="Attribute" />; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static bool IsAttribute(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return typeof(Attribute).IsAssignableFrom(type);
    }

    /// <summary>
    ///     Returns the generic type definition when the type is generic; otherwise, returns the type.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The generic type definition or the original type.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static Type GetGenericTypeDefinitionOrSelf(this Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.IsGenericType ? type.GetGenericTypeDefinition() : type;
    }
}