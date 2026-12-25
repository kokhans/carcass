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

using System.Xml.Linq;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests;

public sealed class DependencyGuardTests
{
    private static readonly string[] AllowedPackagePrefixes =
    [
        "Microsoft.AspNetCore.",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Extensions.",
        "MongoDB.Driver",
        "IdentityModel"
    ];

    [Fact]
    public void GivenSourceProjects_WhenInspectingReferences_ThenShouldFollowBoundaries()
    {
        string root = FindRepositoryRoot();
        string srcRoot = Path.Combine(root, "src");
        string[] projectFiles = Directory.GetFiles(srcRoot, "*.csproj", SearchOption.AllDirectories);

        projectFiles.ShouldNotBeEmpty();
        foreach (string projectFile in projectFiles)
        {
            XDocument project = XDocument.Load(projectFile);
            string projectName = Path.GetFileNameWithoutExtension(projectFile);

            string[] packages = project.Descendants("PackageReference")
                .Select(element => element.Attribute("Include")?.Value)
                .Where(value => value is not null)
                .Select(value => value!)
                .ToArray();
            packages.ShouldAllBe(package => AllowedPackagePrefixes.Any(prefix =>
                package.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ));

            string[] projectReferences = project.Descendants("ProjectReference")
                .Select(element => element.Attribute("Include")?.Value)
                .Where(value => value is not null)
                .Select(value => Path.GetFileNameWithoutExtension(value!.Replace('\\', Path.DirectorySeparatorChar)))
                .ToArray();
            if (projectName == "Carcass.Core")
                projectReferences.ShouldBeEmpty();
            if (projectName == "Carcass.Data.EntityFrameworkCore")
                projectReferences.ShouldNotContain("Carcass.Data.MongoDb");
            if (projectName == "Carcass.Data.MongoDb")
                projectReferences.ShouldNotContain("Carcass.Data.EntityFrameworkCore");
            if (projectName == "Carcass.Http" || projectName == "Carcass.Logging" || projectName == "Carcass.Metadata")
                projectReferences.ShouldNotContain("Carcass.Data.Core");
            File.Exists(Path.Combine(Path.GetDirectoryName(projectFile)!, "README.md")).ShouldBeTrue();
        }
    }

    [Fact]
    public void GivenEventSourcingSource_WhenInspectingReplay_ThenShouldAvoidReflectionTypeLookup()
    {
        string root = FindRepositoryRoot();
        IEnumerable<string> sourceFiles = Directory.GetFiles(
            Path.Combine(root, "src", "Data", "Carcass.Data.Core", "EventSourcing"),
            "*.cs",
            SearchOption.AllDirectories
        );

        foreach (string sourceFile in sourceFiles)
        {
            string source = File.ReadAllText(sourceFile);
            source.ShouldNotContain("Type.GetType");
            source.ShouldNotContain("AssemblyQualifiedName");
        }
    }

    [Fact]
    public void GivenDependencyConfiguration_WhenInspecting_ThenShouldExcludeDisallowedFrameworks()
    {
        string root = FindRepositoryRoot();
        string props = File.ReadAllText(Path.Combine(root, "Directory.Packages.props"));

        props.ShouldNotContain("MediatR");
        props.ShouldNotContain("Autofac");
        props.ShouldNotContain("Newtonsoft.Json");
        props.ShouldNotContain("Dapper");
        props.ShouldNotContain("Serilog");
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Carcass.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the Carcass repository root.");
    }
}