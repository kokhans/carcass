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
///     Provides reflection and member metadata extension methods.
/// </summary>
public static class ReflectionExtensions
{
    /// <summary>
    ///     Returns the first custom attribute of the specified type.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="member">The member to inspect.</param>
    /// <param name="inherit">Whether inherited attributes are searched.</param>
    /// <returns>The attribute when found; otherwise, <c>null</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="member" /> is null.</exception>
    public static TAttribute? GetAttribute<TAttribute>(
        this MemberInfo member,
        bool inherit = true
    ) where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(member);

        return member.GetCustomAttributes(typeof(TAttribute), inherit).OfType<TAttribute>().FirstOrDefault();
    }

    /// <summary>
    ///     Returns all custom attributes of the specified type.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="member">The member to inspect.</param>
    /// <param name="inherit">Whether inherited attributes are searched.</param>
    /// <returns>The matching attributes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="member" /> is null.</exception>
    public static IReadOnlyList<TAttribute> GetAttributes<TAttribute>(
        this MemberInfo member,
        bool inherit = true
    ) where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(member);

        return member.GetCustomAttributes(typeof(TAttribute), inherit).OfType<TAttribute>().ToList().AsReadOnly();
    }

    /// <summary>
    ///     Determines whether the member has the specified attribute.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="member">The member to inspect.</param>
    /// <param name="inherit">Whether inherited attributes are searched.</param>
    /// <returns><c>true</c> when the attribute exists; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="member" /> is null.</exception>
    public static bool HasAttribute<TAttribute>(
        this MemberInfo member,
        bool inherit = true
    ) where TAttribute : Attribute =>
        member.GetAttribute<TAttribute>(inherit) is not null;

    /// <summary>
    ///     Gets a public instance property value from the object by name.
    /// </summary>
    /// <param name="instance">The object to inspect.</param>
    /// <param name="propertyName">The property name.</param>
    /// <returns>The property value, or <c>null</c> when the instance is null.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="propertyName" /> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the property does not exist.</exception>
    public static object? GetPropertyValue(this object? instance, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(propertyName);

        if (instance is null)
            return null;

        PropertyInfo property = instance.GetType().GetProperty(
                                   propertyName,
                                   BindingFlags.Instance | BindingFlags.Public
                               ) ??
                               throw new ArgumentException(
                                   $"The property '{propertyName}' was not found on '{instance.GetType().FullName}'.",
                                   nameof(propertyName)
                               );

        return property.GetValue(instance);
    }

    /// <summary>
    ///     Attempts to get a public instance property value from the object by name.
    /// </summary>
    /// <param name="instance">The object to inspect.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="value">The property value when found; otherwise, <c>null</c>.</param>
    /// <returns><c>true</c> when the property exists; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="propertyName" /> is null.</exception>
    public static bool TryGetPropertyValue(
        this object? instance,
        string propertyName,
        out object? value
    )
    {
        ArgumentNullException.ThrowIfNull(propertyName);

        if (instance is null)
        {
            value = null;
            return false;
        }

        PropertyInfo? property = instance.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public
        );
        if (property is null)
        {
            value = null;
            return false;
        }

        value = property.GetValue(instance);
        return true;
    }

    /// <summary>
    ///     Attempts to set a public instance property value on the object by name.
    /// </summary>
    /// <param name="instance">The object to update.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="value">The property value to set.</param>
    /// <returns><c>true</c> when the property was set; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="propertyName" /> is null.</exception>
    public static bool TrySetPropertyValue(this object? instance, string propertyName, object? value)
    {
        ArgumentNullException.ThrowIfNull(propertyName);

        if (instance is null)
            return false;

        PropertyInfo? property = instance.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public
        );
        if (property is null || !property.CanWrite)
            return false;

        property.SetValue(instance, value);
        return true;
    }

    /// <summary>
    ///     Returns public properties decorated with the specified attribute.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="type">The type to inspect.</param>
    /// <param name="inherit">Whether inherited attributes are searched.</param>
    /// <returns>The decorated properties.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static IReadOnlyList<PropertyInfo> GetPropertiesWithAttribute<TAttribute>(
        this Type type,
        bool inherit = true
    ) where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(type);

        List<PropertyInfo> properties = [];
        foreach (PropertyInfo property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (property.HasAttribute<TAttribute>(inherit))
                properties.Add(property);
        }

        return properties.AsReadOnly();
    }

    /// <summary>
    ///     Returns public methods decorated with the specified attribute.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type.</typeparam>
    /// <param name="type">The type to inspect.</param>
    /// <param name="inherit">Whether inherited attributes are searched.</param>
    /// <returns>The decorated methods.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static IReadOnlyList<MethodInfo> GetMethodsWithAttribute<TAttribute>(
        this Type type,
        bool inherit = true
    ) where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(type);

        List<MethodInfo> methods = [];
        foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (method.HasAttribute<TAttribute>(inherit))
                methods.Add(method);
        }

        return methods.AsReadOnly();
    }

    /// <summary>
    ///     Determines whether the property is an indexer.
    /// </summary>
    /// <param name="property">The property to inspect.</param>
    /// <returns><c>true</c> when the property has index parameters; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="property" /> is null.</exception>
    public static bool IsIndexer(this PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return property.GetIndexParameters().Length > 0;
    }
}