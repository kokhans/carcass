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

using System.ComponentModel.DataAnnotations;
using Carcass.SignalR.Metrics;
using Carcass.SignalR.Options;
using Carcass.SignalR.Validation;
using Carcass.SignalR.Validation.Abstracts;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.SignalR;

namespace Carcass.SignalR.Filters;

/// <summary>
///     Validates hub arguments and maps exceptions to safe SignalR errors.
/// </summary>
public sealed class CarcassHubErrorFilter : IHubFilter
{
    private readonly IHubMetrics? _metrics;
    private readonly IHubMessageValidator _validator;
    private readonly CarcassSignalROptions _options;

    /// <summary>
    ///     Creates the SignalR error and validation filter.
    /// </summary>
    /// <param name="metrics">The optional metrics recorder.</param>
    /// <param name="validator">The optional message validator.</param>
    /// <param name="options">The optional SignalR options.</param>
    public CarcassHubErrorFilter(
        IHubMetrics? metrics = null,
        IHubMessageValidator? validator = null,
        CarcassSignalROptions? options = null
    )
    {
        _metrics = metrics;
        _validator = validator ?? new HubMessageValidator();
        _options = options ?? new CarcassSignalROptions();
    }

    /// <summary>
    ///     Validates arguments, invokes the hub method, and maps exceptions.
    /// </summary>
    /// <param name="invocationContext">The invocation context.</param>
    /// <param name="next">The next filter or hub method.</param>
    /// <returns>The invocation result.</returns>
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next
    )
    {
        string hubName = invocationContext.Hub.GetType().Name;
        _metrics?.RecordInvocation(hubName, invocationContext.HubMethod.Name);

        try
        {
            _validator.ValidateArguments(invocationContext.HubMethodArguments);
            return await next(invocationContext);
        }
        catch (HubException)
        {
            throw;
        }
        catch (ValidationException exception)
        {
            _metrics?.RecordError(hubName, nameof(ValidationException));
            throw CreateHubException("Validation failed.", exception);
        }
        catch (ArgumentException exception)
        {
            _metrics?.RecordError(hubName, exception.GetType().Name);
            throw CreateHubException("Invalid request.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            _metrics?.RecordError(hubName, nameof(UnauthorizedAccessException));
            throw CreateHubException("Forbidden.", exception);
        }
        catch (KeyNotFoundException exception)
        {
            _metrics?.RecordError(hubName, nameof(KeyNotFoundException));
            throw CreateHubException("Resource not found.", exception);
        }
        catch (OperationCanceledException exception) when (!invocationContext.Context.ConnectionAborted.IsCancellationRequested)
        {
            _metrics?.RecordError(hubName, nameof(OperationCanceledException));
            throw CreateHubException("The operation was canceled.", exception);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _metrics?.RecordError(hubName, exception.GetType().Name);
            throw CreateHubException("An unexpected error occurred.", exception);
        }
    }

    /// <summary>
    ///     Invokes the next connected filter.
    /// </summary>
    /// <param name="context">The lifetime context.</param>
    /// <param name="next">The next filter.</param>
    /// <returns>A task representing the operation.</returns>
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Interface implementation requires an instance method.")]
    public ValueTask OnConnectedAsync(
        HubLifetimeContext context,
        Func<HubLifetimeContext, Task> next
    ) => new(next(context));

    /// <summary>
    ///     Invokes the next disconnected filter.
    /// </summary>
    /// <param name="context">The lifetime context.</param>
    /// <param name="exception">The optional disconnect exception.</param>
    /// <param name="next">The next filter.</param>
    /// <returns>A task representing the operation.</returns>
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Interface implementation requires an instance method.")]
    public ValueTask OnDisconnectedAsync(
        HubLifetimeContext context,
        Exception? exception,
        Func<HubLifetimeContext, Exception?, Task> next
    ) => new(next(context, exception));

    private HubException CreateHubException(string safeMessage, Exception exception) =>
        new(_options.IncludeExceptionDetails ? $"{safeMessage} {exception.Message}" : safeMessage);
}