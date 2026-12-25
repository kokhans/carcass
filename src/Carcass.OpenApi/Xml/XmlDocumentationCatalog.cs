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
using System.Text;
using System.Xml.Linq;
using Carcass.OpenApi.Options;

namespace Carcass.OpenApi.Xml;

internal sealed class XmlDocumentationCatalog
{
    private readonly Dictionary<string, XmlDocumentationEntry> _entries;

    private XmlDocumentationCatalog(Dictionary<string, XmlDocumentationEntry> entries)
    {
        _entries = entries;
    }

    public static XmlDocumentationCatalog Empty { get; } = new([]);

    public static XmlDocumentationCatalog Load(CarcassOpenApiOptions options)
    {
        if (!options.IncludeXmlDocumentation)
            return Empty;

        IEnumerable<string> files = options.XmlDocumentationFiles.Count > 0
            ? options.XmlDocumentationFiles
            : Directory.Exists(AppContext.BaseDirectory)
                ? Directory.EnumerateFiles(AppContext.BaseDirectory, "*.xml")
                : [];

        Dictionary<string, XmlDocumentationEntry> entries = new(StringComparer.Ordinal);
        foreach (string file in files)
        {
            if (!File.Exists(file))
            {
                if (options.XmlDocumentationFiles.Count > 0)
                    throw new FileNotFoundException("XML documentation file was not found.", file);
                continue;
            }

            XDocument document = XDocument.Load(file);
            foreach (XElement member in document.Descendants("member"))
            {
                string? name = member.Attribute("name")?.Value;
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                Dictionary<string, string> parameters = new(StringComparer.OrdinalIgnoreCase);
                foreach (XElement parameter in member.Elements("param"))
                {
                    string? parameterName = parameter.Attribute("name")?.Value;
                    string? parameterDescription = Normalize(parameter.Value);
                    if (!string.IsNullOrWhiteSpace(parameterName) && !string.IsNullOrWhiteSpace(parameterDescription))
                        parameters[parameterName] = parameterDescription;
                }

                Dictionary<string, string> responses = new(StringComparer.Ordinal);
                foreach (XElement response in member.Elements("response"))
                {
                    string? code = response.Attribute("code")?.Value;
                    string? description = Normalize(response.Value);
                    if (!string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(description))
                        responses[code] = description;
                }

                entries[name] = new XmlDocumentationEntry(
                    Normalize(member.Element("summary")?.Value),
                    Normalize(member.Element("remarks")?.Value),
                    parameters,
                    responses
                );
            }
        }

        return new XmlDocumentationCatalog(entries);
    }

    public bool TryGetMethod(MethodInfo? method, out XmlDocumentationEntry documentation)
    {
        documentation = XmlDocumentationEntry.Empty;
        if (method is null)
            return false;

        return _entries.TryGetValue(GetMethodMemberId(method), out documentation!);
    }

    private static string GetMethodMemberId(MethodInfo method)
    {
        StringBuilder builder = new("M:");
        builder.Append(GetTypeMemberName(method.DeclaringType));
        builder.Append('.');
        builder.Append(method.Name);
        if (method.IsGenericMethod)
            builder.Append("``").Append(method.GetGenericArguments().Length);

        ParameterInfo[] parameters = method.GetParameters();
        if (parameters.Length > 0)
        {
            builder.Append('(');
            builder.Append(string.Join(",", parameters.Select(parameter => GetParameterTypeName(parameter.ParameterType))));
            builder.Append(')');
        }

        return builder.ToString();
    }

    private static string GetTypeMemberName(Type? type)
    {
        if (type is null)
            return string.Empty;

        if (type.IsGenericType)
        {
            StringBuilder generic = new("M:");
            generic.Clear();
            generic.Append((type.GetGenericTypeDefinition().FullName ?? type.Name).Replace('+', '.'));
            generic.Append('{');
            generic.Append(string.Join(",", type.GetGenericArguments().Select(GetParameterTypeName)));
            generic.Append('}');
            return generic.ToString();
        }

        return (type.FullName ?? type.Name).Replace('+', '.');
    }

    private static string GetParameterTypeName(Type type)
    {
        if (type.IsByRef)
            return GetParameterTypeName(type.GetElementType()!);
        if (type.IsArray)
            return $"{GetParameterTypeName(type.GetElementType()!)}[]";

        if (type.IsGenericType)
        {
            StringBuilder generic = new();
            generic.Append((type.GetGenericTypeDefinition().FullName ?? type.Name).Replace('+', '.'));
            generic.Append('{');
            generic.Append(string.Join(",", type.GetGenericArguments().Select(GetParameterTypeName)));
            generic.Append('}');
            return generic.ToString();
        }

        return (type.FullName ?? type.Name).Replace('+', '.');
    }

    private static string Normalize(string? value) => string.Join(
        " ",
        (value ?? string.Empty)
            .Split((char[]) [' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)
    );
}

internal sealed class XmlDocumentationEntry(
    string summary,
    string remarks,
    IReadOnlyDictionary<string, string> parameters,
    IReadOnlyDictionary<string, string> responses
)
{
    public static XmlDocumentationEntry Empty { get; } = new(
        string.Empty,
        string.Empty,
        new Dictionary<string, string>(),
        new Dictionary<string, string>()
    );

    public string Summary { get; } = summary;

    public string Remarks { get; } = remarks;

    public IReadOnlyDictionary<string, string> Parameters { get; } = parameters;

    public IReadOnlyDictionary<string, string> Responses { get; } = responses;
}