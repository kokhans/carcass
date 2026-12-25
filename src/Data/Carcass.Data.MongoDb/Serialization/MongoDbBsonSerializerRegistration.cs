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

using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace Carcass.Data.MongoDb.Serialization;

/// <summary>
///     Registers Carcass MongoDB BSON serializers once in a thread-safe manner.
/// </summary>
internal static class MongoDbBsonSerializerRegistration
{
    private static readonly object SyncRoot = new();
    private static bool _isRegistered;

    /// <summary>
    ///     Ensures the default Carcass BSON serializers are registered.
    /// </summary>
    public static void EnsureRegistered()
    {
        if (_isRegistered)
            return;

        lock (SyncRoot)
        {
            if (_isRegistered)
                return;

            BsonSerializer.RegisterSerializer(new DecimalSerializer(BsonType.Decimal128));
            BsonSerializer.RegisterSerializer(
                new NullableSerializer<decimal>(new DecimalSerializer(BsonType.Decimal128))
            );

            _isRegistered = true;
        }
    }
}