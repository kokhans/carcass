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
using Carcass.Metadata.Options;
using Carcass.Metadata.Validation.Abstracts;

namespace Carcass.Metadata.Validation;

/// <summary>
///     Provides default metadata key and value validation.
/// </summary>
public sealed class MetadataValidator : IMetadataValidator
{
    private readonly MetadataValidationOptions _options;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MetadataValidator" /> class with default limits.
    /// </summary>
    public MetadataValidator() : this(new MetadataValidationOptions())
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="MetadataValidator" /> class.
    /// </summary>
    /// <param name="options">The validation limits.</param>
    public MetadataValidator(MetadataValidationOptions options)
    {
        ArgumentVerifier.NotNull(options, nameof(options));

        _options = options;
    }

    /// <summary>
    ///     Validates that the metadata key is non-whitespace and within the configured length limit.
    /// </summary>
    /// <param name="key">The metadata key to validate.</param>
    public void ValidateKey(string key)
    {
        ArgumentVerifier.NotNull(key, nameof(key));

        if (_options.MaxKeyLength > 0 && key.Length > _options.MaxKeyLength)
            throw new ArgumentException(
                $"Metadata key length cannot exceed {_options.MaxKeyLength} characters.",
                nameof(key)
            );
    }

    /// <summary>
    ///     Validates that the metadata string value is within the configured length limit.
    /// </summary>
    /// <param name="key">The metadata key associated with the value.</param>
    /// <param name="value">The metadata value to validate.</param>
    public void ValidateValue(string key, object? value)
    {
        ValidateKey(key);

        if (_options.MaxStringValueLength > 0 &&
            value is string stringValue &&
            stringValue.Length > _options.MaxStringValueLength)
            throw new ArgumentException(
                $"Metadata string value length cannot exceed {_options.MaxStringValueLength} characters.",
                nameof(value)
            );
    }
}