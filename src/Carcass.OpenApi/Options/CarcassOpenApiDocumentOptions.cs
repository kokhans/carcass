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

namespace Carcass.OpenApi.Options;

/// <summary>
///     Describes one versioned OpenAPI document.
/// </summary>
public sealed class CarcassOpenApiDocumentOptions
{
    /// <summary>
    ///     Gets or sets the document name used in the document endpoint route.
    /// </summary>
    public string Name { get; set; } = "v1";

    /// <summary>
    ///     Gets or sets the document title.
    /// </summary>
    public string Title { get; set; } = "Carcass API";

    /// <summary>
    ///     Gets or sets the document version.
    /// </summary>
    public string Version { get; set; } = "v1";

    /// <summary>
    ///     Gets or sets the optional document description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the document is listed in the UI.
    /// </summary>
    public bool IncludeInUi { get; set; } = true;
}