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

using System.Text.Json.Serialization;
using Carcass.Core.Json.Converters;

namespace Carcass.Core;

/// <summary>
///     Represents the result of an operation which can either succeed or fail, encapsulating associated data or error
///     information.
/// </summary>
/// <typeparam name="T">The type of the payload contained in the result if the operation succeeds.</typeparam>
public sealed class Result<T>
{
    /// <summary>
    ///     Represents the result of an operation, encapsulating success or failure states with optional payload and failure
    ///     details.
    /// </summary>
    [JsonConstructor]
    private Result(
        T? payload = default,
        string? failureReason = null,
        Exception? failureException = null,
        KeyValuePair<Type, object>? failureData = null
    ) : this(
        payload,
        failureReason,
        failureException,
        failureData,
        failureException is null && string.IsNullOrWhiteSpace(failureReason)
    )
    {
    }

    private Result(
        T? payload,
        string? failureReason,
        Exception? failureException,
        KeyValuePair<Type, object>? failureData,
        bool isSuccess
    )
    {
        Payload = payload;
        FailureReason = failureReason;
        FailureException = failureException;
        FailureData = failureData;
        IsSuccess = isSuccess;
    }

    /// <summary>
    ///     Gets the payload of the operation, representing the successful result if the operation completed without errors.
    /// </summary>
    /// <remarks>
    ///     This property holds the value resulting from a successful operation. If the operation fails, this property
    ///     will contain the default value of the type or null, depending on the generic type.
    /// </remarks>
    /// <value>
    ///     The result of the operation if it is successful; otherwise, default or null.
    /// </value>
    public T? Payload { get; }

    /// <summary>
    ///     Gets the reason for the failure in the operation, if applicable.
    /// </summary>
    /// <value>
    ///     A string describing the reason for the failure, or null if the operation was successful.
    /// </value>
    /// <exception cref="ArgumentException">
    ///     Thrown when attempting to set an invalid failure reason.
    /// </exception>
    public string? FailureReason { get; }

    /// <summary>
    ///     Gets the exception object describing the failure that occurred during the operation, if any.
    /// </summary>
    /// <remarks>
    ///     This property holds an exception instance when an operation fails due to an exception.
    ///     It provides detailed information about the error condition, which may be useful for debugging or logging.
    /// </remarks>
    /// <value>An <see cref="Exception" /> instance if the operation failed due to an exception; otherwise, null.</value>
    [JsonIgnore]
    public Exception? FailureException { get; }

    /// <summary>
    ///     Represents additional data about the failure, including the type and associated object.
    /// </summary>
    /// <remarks>
    ///     This property can provide extended information about the failure by associating
    ///     the failure with a specific data type and a corresponding object.
    /// </remarks>
    /// <returns>
    ///     A <see cref="KeyValuePair{TKey, TValue}" /> where the key is a <see cref="Type" /> representing
    ///     the type of the failure data and the value is the associated object. Returns null
    ///     if no failure data is specified.
    /// </returns>
    [JsonConverter(typeof(ResultFailureDataJsonConverter))]
    public KeyValuePair<Type, object>? FailureData { get; }

    /// <summary>
    ///     Indicates whether the operation represented by the <see cref="Result{T}" /> instance completed successfully.
    /// </summary>
    /// <value>
    ///     <c>true</c> when the result was created as successful; otherwise, <c>false</c>.
    /// </value>
    public bool IsSuccess { get; }

    /// <summary>
    ///     Creates a failed <see cref="Result{T}" /> object with the specified failure details.
    /// </summary>
    /// <param name="failureException">The exception that caused the failure, if any.</param>
    /// <param name="failureReason">The reason for the failure, as a string.</param>
    /// <param name="failureType">The type associated with additional failure data.</param>
    /// <param name="failureData">The additional failure data associated with the specified failure type.</param>
    /// <returns>A failed <see cref="Result{T}" /> containing failure details.</returns>
    /// <exception cref="ArgumentException">
    ///     Thrown when both <paramref name="failureException" /> and a non-whitespace
    ///     <paramref name="failureReason" /> are missing.
    /// </exception>
    public static Result<T> Fail(
        Exception? failureException = null,
        string? failureReason = null,
        Type? failureType = null,
        object? failureData = null
    )
    {
        ArgumentVerifier.Requires(
            failureException is not null || !string.IsNullOrWhiteSpace(failureReason),
            $"{nameof(failureException)} and {nameof(failureReason)} must not be null."
        );

        string? resolvedFailureReason = !string.IsNullOrWhiteSpace(failureReason)
            ? failureReason
            : failureException?.GetBaseException().Message;

        if (string.IsNullOrWhiteSpace(resolvedFailureReason) && failureException is not null)
            resolvedFailureReason = failureException.GetBaseException().GetType().Name;

        return new Result<T>(
            default,
            resolvedFailureReason,
            failureException,
            failureType is not null && failureData is not null
                ? new KeyValuePair<Type, object>(failureType, failureData)
                : null,
            false
        );
    }

    /// <summary>
    ///     Creates a successful result with the specified payload.
    /// </summary>
    /// <param name="payload">The payload to encapsulate in the result. Can be null.</param>
    /// <returns>A <see cref="Result{T}" /> object representing a successful operation.</returns>
    public static Result<T> Success(T? payload) => new(payload, null, null, null, true);

    /// <summary>
    ///     Maps the payload of a successful result to a new payload.
    /// </summary>
    /// <typeparam name="TNew">The mapped payload type.</typeparam>
    /// <param name="mapper">The mapping function.</param>
    /// <returns>A mapped result or a failed result preserving failure details.</returns>
    public Result<TNew> Map<TNew>(Func<T?, TNew?> mapper)
    {
        ArgumentVerifier.NotNull(mapper, nameof(mapper));

        if (!IsSuccess)
            return Result<TNew>.Fail(
                FailureException,
                FailureReason,
                FailureData?.Key,
                FailureData?.Value
            );

        try
        {
            return Result<TNew>.Success(mapper(Payload));
        }
        catch (Exception exception)
        {
            return Result<TNew>.Fail(exception);
        }
    }

    /// <summary>
    ///     Binds the payload of a successful result to another result.
    /// </summary>
    /// <typeparam name="TNew">The resulting payload type.</typeparam>
    /// <param name="binder">The binding function.</param>
    /// <returns>The bound result or a failed result preserving failure details.</returns>
    public Result<TNew> Bind<TNew>(Func<T?, Result<TNew>> binder)
    {
        ArgumentVerifier.NotNull(binder, nameof(binder));

        if (!IsSuccess)
            return Result<TNew>.Fail(
                FailureException,
                FailureReason,
                FailureData?.Key,
                FailureData?.Value
            );

        try
        {
            Result<TNew> bound = binder(Payload)
                                 ?? throw new InvalidOperationException("The binder returned null.");

            return bound;
        }
        catch (Exception exception)
        {
            return Result<TNew>.Fail(exception);
        }
    }

    /// <summary>
    ///     Executes either the success or failure selector for this result.
    /// </summary>
    /// <typeparam name="TResult">The matched result type.</typeparam>
    /// <param name="onSuccess">The selector invoked for successful results.</param>
    /// <param name="onFailure">The selector invoked for failed results.</param>
    /// <returns>The selected value.</returns>
    public TResult Match<TResult>(
        Func<T?, TResult> onSuccess,
        Func<Result<T>, TResult> onFailure
    )
    {
        ArgumentVerifier.NotNull(onSuccess, nameof(onSuccess));
        ArgumentVerifier.NotNull(onFailure, nameof(onFailure));

        return IsSuccess ? onSuccess(Payload) : onFailure(this);
    }
}

/// <summary>
///     Represents a result without a payload.
/// </summary>
public sealed class Result
{
    private Result(bool isSuccess, Exception? failureException, string? failureReason)
    {
        IsSuccess = isSuccess;
        FailureException = failureException;
        FailureReason = failureReason;
    }

    /// <summary>
    ///     Gets a value indicating whether the operation succeeded.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    ///     Gets the exception that caused the failure, if any.
    /// </summary>
    public Exception? FailureException { get; }

    /// <summary>
    ///     Gets the failure reason, if any.
    /// </summary>
    public string? FailureReason { get; }

    /// <summary>
    ///     Creates a successful result.
    /// </summary>
    /// <returns>A successful result.</returns>
    public static Result Success() => new(true, null, null);

    /// <summary>
    ///     Creates a failed result.
    /// </summary>
    /// <param name="failureException">The exception that caused the failure, if any.</param>
    /// <param name="failureReason">The failure reason, if any.</param>
    /// <returns>A failed result.</returns>
    /// <exception cref="ArgumentException">Thrown when no failure details are provided.</exception>
    public static Result Fail(Exception? failureException = null, string? failureReason = null)
    {
        ArgumentVerifier.Requires(
            failureException is not null || !string.IsNullOrWhiteSpace(failureReason),
            $"{nameof(failureException)} and {nameof(failureReason)} must not be null."
        );

        string? resolvedFailureReason = !string.IsNullOrWhiteSpace(failureReason)
            ? failureReason
            : failureException?.GetBaseException().Message;

        if (string.IsNullOrWhiteSpace(resolvedFailureReason) && failureException is not null)
            resolvedFailureReason = failureException.GetBaseException().GetType().Name;

        return new Result(false, failureException, resolvedFailureReason);
    }
}