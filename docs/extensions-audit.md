# Extension Method Audit

The audit covers all Carcass.Core extension methods against .NET 11 and referenced Microsoft.Extensions APIs.

## Summary

- Reviewed 464 extension methods across 35 extension classes.
- Removed 85 declarations that duplicate a direct platform or Microsoft.Extensions API.
- Retained 379 declarations that provide Carcass-specific semantics, null contracts, or multi-step helpers without a direct platform equivalent.
- Kept one extension class per file and merged no overloads because no duplicate signatures remained.

## Removed Methods

| File | Method | Replacement | Rationale |
| --- | --- | --- | --- |
| `AssemblyExtensions.cs` | `GetAttribute` | `CustomAttributeExtensions.GetCustomAttribute<T>` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `AssemblyExtensions.cs` | `GetAttributes` | `CustomAttributeExtensions.GetCustomAttributes<T>` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `BooleanExtensions.cs` | `ToInt32` | `Convert.ToInt32` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ByteArrayExtensions.cs` | `ToHexString` | `Convert.ToHexString` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ByteArrayExtensions.cs` | `ToBase64String` | `Convert.ToBase64String` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ByteArrayExtensions.cs` | `Base64ToBytes` | `Convert.FromBase64String` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ByteArrayExtensions.cs` | `ToMemoryStream` | `new MemoryStream(bytes)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ByteArrayExtensions.cs` | `ToUtf8String` | `Encoding.UTF8.GetString` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ByteArrayExtensions.cs` | `CopySlice` | `ReadOnlySpan<byte>.ToArray()` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `CharExtensions.cs` | `IsAsciiLetter` | `char.IsAsciiLetter` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `CharExtensions.cs` | `IsAsciiDigit` | `char.IsAsciiDigit` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `CharExtensions.cs` | `IsAsciiLetterOrDigit` | `char.IsAsciiLetterOrDigit` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `CharExtensions.cs` | `IsHexDigit` | `char.IsAsciiHexDigit` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `CharExtensions.cs` | `Repeat` | `new string(value, count)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `DateOnlyExtensions.cs` | `DaysInMonth` | `DateTime.DaysInMonth` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `DateTimeExtensions.cs` | `IsLeapYear` | `DateTime.IsLeapYear` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `DateTimeExtensions.cs` | `ToDateOnly` | `DateOnly.FromDateTime` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `DateTimeOffsetExtensions.cs` | `ToDateOnly` | `DateOnly.FromDateTime` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `DateTimeOffsetExtensions.cs` | `ToTimeOnly` | `TimeOnly.FromDateTime` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `DoubleExtensions.cs` | `Clamp` | `Math.Clamp` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumExtensions.cs` | `ParseEnum` | `Enum.Parse` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumExtensions.cs` | `TryParseEnum` | `Enum.TryParse` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumExtensions.cs` | `IsDefined` | `Enum.IsDefined` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `HasItems` | `Enumerable.Any()` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `None` | `!Enumerable.Any()` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `None` | `!Enumerable.Any()` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `IsSingle` | `Enumerable.Count()` or `Enumerable.Single` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `CountOf` | `Enumerable.Count()` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `ToQueue` | `new Queue<T>(source)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `ToStack` | `new Stack<T>(source)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `ToLinkedList` | `new LinkedList<T>(source)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `ToObservableCollection` | `new ObservableCollection<T>(source)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `ToReadOnlyCollection` | `new ReadOnlyCollection<T>(source)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `ToDelimitedString` | `string.Join(separator, values)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `EnumerableExtensions.cs` | `Flatten` | `Enumerable.SelectMany` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ExceptionExtensions.cs` | `GetBaseMessage` | `Exception.GetBaseException().Message` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ExceptionExtensions.cs` | `IsCancellation` | `is OperationCanceledException` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `GuidExtensions.cs` | `IsEmpty` | `value == Guid.Empty` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `GuidExtensions.cs` | `IsNotEmpty` | `value != Guid.Empty` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `GuidExtensions.cs` | `ToStringWithoutHyphens` | `Guid.ToString("N")` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `NumericExtensions.cs` | `IsPositive` | `INumberBase<T>.IsPositive` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `NumericExtensions.cs` | `IsNegative` | `INumberBase<T>.IsNegative` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `NumericExtensions.cs` | `IsZero` | `INumberBase<T>.IsZero` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `NumericExtensions.cs` | `IsEven` | `INumberBase<T>.IsEvenInteger` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `NumericExtensions.cs` | `IsOdd` | `INumberBase<T>.IsOddInteger` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `IsNull` | `is null` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `IsNotNull` | `is not null` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `IsSameReferenceAs` | `ReferenceEquals` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `DefaultIfNull` | `??` operator | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `IsIn` | `Enumerable.Contains` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `IsNotIn` | `!Enumerable.Contains` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `As` | `as` operator | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `ToNullString` | `value?.ToString() ?? string.Empty` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ObjectExtensions.cs` | `ToSingleArray` | `[value]` collection expression | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ReflectionExtensions.cs` | `GetAttribute` | `CustomAttributeExtensions.GetCustomAttribute<T>` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ReflectionExtensions.cs` | `GetAttributes` | `CustomAttributeExtensions.GetCustomAttributes<T>` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `ReflectionExtensions.cs` | `HasAttribute` | `MemberInfo.IsDefined` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StreamExtensions.cs` | `Rewind` | `Stream.Position = 0` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringBuilderExtensions.cs` | `AppendJoin` | `StringBuilder.AppendJoin` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `ToTitleCase` | `CultureInfo.InvariantCulture.TextInfo.ToTitleCase(...)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `ToCommaSeparated` | `string.Join(",", values)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `IsNullOrEmpty` | `string.IsNullOrEmpty` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `IsNullOrWhiteSpace` | `string.IsNullOrWhiteSpace` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `IsNotNullOrEmpty` | `!string.IsNullOrEmpty` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `IsNotNullOrWhiteSpace` | `!string.IsNullOrWhiteSpace` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `EqualsIgnoreCase` | `string.Equals(string, string, StringComparison)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `ContainsIgnoreCase` | `string.Contains(string, StringComparison)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `StartsWithIgnoreCase` | `string.StartsWith(string, StringComparison)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `EndsWithIgnoreCase` | `string.EndsWith(string, StringComparison)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `ReplaceIgnoreCase` | `string.Replace(string, string, StringComparison)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `ToBase64` | `Convert.ToBase64String(Encoding.UTF8.GetBytes(...))` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `FromBase64` | `Convert.FromBase64String` and `Encoding.UTF8.GetString` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `ComputeSha256` | `Convert.ToHexStringLower(SHA256.HashData(...))` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `StringExtensions.cs` | `ToEnum` | `Enum.TryParse` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TaskExtensions.cs` | `WhenAll` | `Task.WhenAll` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TaskExtensions.cs` | `WhenAll` | `Task.WhenAll` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TimeOnlyExtensions.cs` | `ToTimeOnly` | `TimeOnly.FromDateTime` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TypeExtensions.cs` | `IsNullable` | `Nullable.GetUnderlyingType(type) is not null` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TypeExtensions.cs` | `UnwrapNullable` | `Nullable.GetUnderlyingType(type) ?? type` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TypeExtensions.cs` | `GetDefaultValue` | `Activator.CreateInstance(type)` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TypeExtensions.cs` | `Implements` | `Type.IsAssignableFrom` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TypeExtensions.cs` | `IsDerivedFrom` | `Type.IsAssignableFrom` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TypeExtensions.cs` | `CreateInstance` | `Activator.CreateInstance` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `TypeExtensions.cs` | `CreateInstance` | `Activator.CreateInstance` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |
| `UriExtensions.cs` | `GetQueryString` | `Uri.Query` | Direct equivalent already exists in .NET 11 or a referenced Microsoft.Extensions package. |

## Retained Methods

| File | Methods |
| --- | --- |
| `AssemblyExtensions.cs` | `GetTypesSafely`, `GetVersionString` |
| `BooleanExtensions.cs` | `IfTrue`, `IfFalse`, `IfTrueElse`, `ToYesNo`, `Toggle` |
| `ByteArrayExtensions.cs` | `Combine` |
| `CharExtensions.cs` | `ToAscii`, `IsVowel`, `IsConsonant` |
| `CollectionExtensions.cs` | `AddRange`, `AddIf`, `AddIfNotContains`, `ClearAndAddRange`, `RemoveRange`, `RemoveAll`, `InsertFirst`, `InsertSorted`, `RemoveLast`, `ReplaceAll`, `Swap`, `RemoveAtFast`, `GetRandomItem`, `EnqueueRange`, `IReadOnlyList`, `PushRange`, `IReadOnlyList`, `AddRange` |
| `ComparableExtensions.cs` | `IsBetween`, `Clamp`, `IsGreaterThan`, `IsGreaterThanOrEqualTo`, `IsLessThan`, `IsLessThanOrEqualTo`, `MaxWith`, `MinWith` |
| `CorrelationIdAccessorExtensions.cs` | `GetCorrelationId` |
| `DateOnlyExtensions.cs` | `StartOfWeek`, `EndOfWeek`, `StartOfMonth`, `EndOfMonth`, `StartOfYear`, `EndOfYear`, `IsWeekend`, `IsWeekday`, `IsFirstDayOfMonth`, `IsLastDayOfMonth`, `Age`, `AddBusinessDays`, `NextBusinessDay`, `ToDateTimeOffset`, `IsSameMonth`, `IsSameYear`, `StartOfQuarter`, `EndOfQuarter` |
| `DateTimeExtensions.cs` | `StartOfDay`, `EndOfDay`, `StartOfWeek`, `EndOfWeek`, `StartOfMonth`, `EndOfMonth`, `StartOfYear`, `EndOfYear`, `StartOfQuarter`, `EndOfQuarter`, `IsWeekend`, `IsWeekday`, `IsLeapDay`, `IsFirstDayOfMonth`, `IsLastDayOfMonth`, `DaysInMonth`, `Age`, `AddBusinessDays`, `NextBusinessDay`, `NextDayOfWeek`, `ToUnixTimeSeconds`, `ToUnixTimeMilliseconds`, `Overlaps`, `IsSameDay`, `IsSameMonth`, `IsSameYear`, `StartOfHour`, `EndOfHour` |
| `DateTimeOffsetExtensions.cs` | `StartOfDay`, `EndOfDay`, `StartOfWeek`, `EndOfWeek`, `StartOfMonth`, `EndOfMonth`, `StartOfYear`, `EndOfYear`, `IsWeekend`, `IsWeekday`, `IsSameDay`, `IsSameMonth`, `IsSameYear`, `StartOfHour`, `EndOfHour` |
| `DecimalExtensions.cs` | `IsApproximatelyEqual`, `PercentageOf`, `RemoveTrailingZeros`, `ToPercentageString`, `RoundToNearest` |
| `DelegateExtensions.cs` | `InvokeIfNotNull`, `InvokeIfNotNull`, `InvokeIfNotNull`, `InvokeOrDefault`, `InvokeOrDefault`, `Raise`, `Raise` |
| `DictionaryExtensions.cs` | `GetRequiredValue`, `AddOrUpdate`, `GetOrCreate`, `Increment`, `Increment`, `RemoveWhere`, `RemoveKeys`, `IDictionary`, `ContainsSameKeys`, `DictionaryEquals`, `Dictionary`, `IReadOnlyDictionary`, `AddOrUpdate`, `ContainsValue`, `ForEach` |
| `DoubleExtensions.cs` | `IsApproximatelyEqual`, `PercentageOf` |
| `EnumExtensions.cs` | `GetDescription`, `HasDescription`, `GetDisplayName`, `IReadOnlyList` |
| `EnumerableExtensions.cs` | `GetOrAdd`, `TryUpdate`, `Random`, `Multiply`, `IsSequential`, `IsSequential`, `IsSequential`, `ReadOnlyCollection`, `ReadOnlyDictionary`, `IsNullOrEmpty`, `IEnumerable`, `CountDistinct`, `HasDuplicates`, `IReadOnlyList`, `IEnumerable`, `IEnumerable`, `IEnumerable`, `IEnumerable`, `IEnumerable`, `IEnumerable`, `IEnumerable`, `IEnumerable`, `IReadOnlyList`, `IReadOnlyList`, `IReadOnlyList`, `ContainsAny`, `ContainsAll`, ``, `IndexOf`, `LastIndexOf`, `IReadOnlyList`, `IsSorted`, `IReadOnlyList`, `IEnumerable`, `ForEach`, `ForEach`, `ForEachAsync`, `ForEachAsync`, `TryGetFirst`, `TryGetFirst`, `TryGetSingle`, `AggregateOrDefault`, `Dictionary`, `FirstIndexWhere`, `LastIndexWhere`, `TryGetLast`, `TryGetLast`, `TryGetSingle`, `IReadOnlyList`, `IReadOnlyList`, `IReadOnlyList`, `Mode`, `IReadOnlyList`, `IEnumerable`, `IEnumerable`, `IEnumerable`, `IEnumerable` |
| `ExceptionExtensions.cs` | `GetInnermostException`, `GetAllMessages`, `HasInnerException`, `ToLogString` |
| `GuidExtensions.cs` | `ToBase64String`, `FromBase64Guid` |
| `HttpStatusCodeExtensions.cs` | `IsSuccessHttpStatusCode`, `IsClientErrorsHttpStatusCode`, `IsServerErrorsHttpStatusCode` |
| `Int32Extensions.cs` | `IsPrime`, `ToOrdinal`, `ToExcelColumnName`, `Times`, `Times`, `RangeTo`, `ToGuid`, `IsDivisibleBy`, `GreatestCommonDivisor`, `LeastCommonMultiple` |
| `Int64Extensions.cs` | `ToFileSize`, `ToOrdinal`, `ToGuid`, `IsPrime` |
| `NumericExtensions.cs` | `AbsoluteDifference`, `Square`, `PercentageOf` |
| `ObjectExtensions.cs` | `IsDefault`, `IfNotNull`, `IfNotNull`, `IfNotNull`, `IfNotNull`, `Pipe`, `Apply`, `If`, `If`, `ThrowIf`, `TryDispose`, `IfNull`, `IfNull` |
| `ReflectionExtensions.cs` | `GetPropertyValue`, `TryGetPropertyValue`, `TrySetPropertyValue`, `IReadOnlyList`, `IReadOnlyList`, `IsIndexer` |
| `StatisticsExtensions.cs` | `Median`, `Median`, `Variance`, `StandardDeviation`, `StandardDeviation`, `Percentile`, `Product`, `Product`, `Product`, `Product`, `SumOfSquares`, `SumOfSquares` |
| `StreamExtensions.cs` | `ToByteArray`, `ReadToEnd`, `WriteString`, `ToMemoryStream` |
| `StringBuilderExtensions.cs` | `AppendIf`, `AppendLineIf`, `AppendIfNotNull`, `AppendLineIfNotNull`, `TrimEnd`, `TrimStart` |
| `StringExtensions.cs` | `ToAscii`, `SplitCapitalizedWords`, `ToUpperFirstLetter`, `ToLowerFirstLetter`, `ToSnakeCase`, `ToKebabCase`, `ToPascalCase`, `ToCamelCase`, `ToDisplayName`, `AppendTrailingSlash`, `TrimTrailingSlash`, `ToSlug`, `NullIfEmpty`, `NullIfWhiteSpace`, `DefaultIfNullOrEmpty`, `DefaultIfNullOrWhiteSpace`, `Or`, `EqualsAny`, `ContainsAny`, `ContainsAll`, `RemovePrefix`, `RemoveSuffix`, `LeftOf`, `RightOf`, `Between`, `Left`, `Right`, `Mid`, `Truncate`, `InnerTruncate`, `RemoveWhitespace`, `Reverse`, `ReverseWords`, `WordCount`, `Repeat`, `IsPalindrome`, `IsNumeric`, `IsInteger`, `IsBoolean`, `IsGuid`, `IsDateTime`, `IsValidUri`, `ToInt32`, `ToInt64`, `ToDecimal`, `ToDouble`, `ToBoolean`, `ToDateTime`, `ToGuid`, `ToUtf8Bytes`, `ToMemoryStream`, `TryFromBase64`, `StripHtmlTags`, `SplitLines`, `SplitIntoChunks`, `NormalizeLineEndings`, `Mask`, `StartsWithAny`, `StartsWithAnyIgnoreCase`, `EndsWithAny`, `EndsWithAnyIgnoreCase`, `EqualsAnyIgnoreCase`, `ContainsAnyIgnoreCase`, `ContainsAllIgnoreCase`, `CountOccurrences`, `HasMultipleInstancesOf`, `IndexOfOccurrence`, `ReplaceFirst`, `ReplaceLast`, `RemoveDigits`, `RemoveLetters`, `RemoveSpecialCharacters`, `OnlyDigits`, `OnlyLetters`, `IsAscii`, `IsUpper`, `IsLower`, `ToDateTimeOffset`, `ToTimeSpan` |
| `TaskExtensions.cs` | `Task`, `TapAsync`, `Task`, `Task`, `IgnoreCancellation` |
| `TenantIdAccessorExtensions.cs` | `GetTenantId` |
| `TimeOnlyExtensions.cs` | `IsBetween`, `IsMorning`, `IsAfternoon`, `IsEvening`, `RoundToMinutes` |
| `TimeSpanExtensions.cs` | `IsPositive`, `IsNegative`, `IsZero`, `ToHumanString`, `RoundTo`, `FloorTo`, `CeilingTo`, `Multiply`, `Sum`, `Average` |
| `TypeExtensions.cs` | `IsNumeric`, `IsString`, `IsBoolean`, `IsInteger`, `IsFloatingPoint`, `IsDateTime`, `IsStatic`, `IsSubclassOfRawGeneric`, `GetAllBaseTypes`, `GetEnumerableElementType`, `HasDefaultConstructor`, `GetFriendlyName`, `IsTask`, `IsCollection`, `IsDictionary`, `IsAttribute`, `GetGenericTypeDefinitionOrSelf` |
| `UriExtensions.cs` | `IsWebUri`, `GetQueryParameters`, `AddQueryParameter`, `RemoveQueryParameter`, `GetFileName` |
| `UserIdAccessorExtensions.cs` | `GetUserId` |
