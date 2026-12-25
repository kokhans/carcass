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

using Carcass.Data.Core.Entities.Abstracts;
using MongoDB.Bson;

namespace Carcass.Data.MongoDb.Entities.Abstracts;

// ReSharper disable once UnusedType.Global
/// <summary>
///     Represents a MongoDB document that is uniquely identifiable and belongs to a specific tenant.
/// </summary>
/// <remarks>
///     This interface combines tenant-specific identification capabilities from <see cref="ITenantifiable{TId}" />
///     with document-specific identification through <see cref="IIdentifiableDocument" />, utilizing <c>ObjectId</c>
///     as the identifier type.
/// </remarks>
public interface ITenantifiableDocument : ITenantifiable<ObjectId>, IIdentifiableDocument;