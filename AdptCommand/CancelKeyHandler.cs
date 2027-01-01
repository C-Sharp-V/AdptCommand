namespace CSharpV.Adpt.Command;

using System;
using System.Threading;
using CSharpV.StrykerTools;
using McMaster.Extensions.CommandLineUtils;

/// <summary>
/// Turns the first Ctrl+C pressed on a console into a cancellation request, and lets the next ones terminate the process.
/// </summary>
internal sealed class CancelKeyHandler : IDisposable
{
    #region Init
    /// <summary>
    /// Initializes a new instance of the <see cref="CancelKeyHandler"/> class.
    /// </summary>
    /// <param name="console">The console that receives Ctrl+C.</param>
    public CancelKeyHandler(IConsole console)
    {
        Console = console;
        Token = Source.Token;
        Console.CancelKeyPress += OnCancelKeyPress;
    }
    #endregion

    #region Properties
    /// <summary>
    /// Gets the token canceled when the user presses Ctrl+C.
    /// </summary>
    public CancellationToken Token { get; }
    #endregion

    /// <inheritdoc/>
    public void Dispose()
    {
        Console.CancelKeyPress -= OnCancelKeyPress;

        lock (SourceLock)
        {
            IsDisposed = true;

            // The source has no timer and its wait handle is never created, so disposing of it frees nothing, but CA2213 requires the call.
            _ = Source.DisposeAlways();
        }
    }

    // The event is raised on a thread of its own, possibly while Dispose runs.
    private void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs args)
    {
        if (args.SpecialKey != ConsoleSpecialKey.ControlC)
            return;

        lock (SourceLock)
        {
            // Cancel if not disposed and cancellation is not requested. The logical AND operator is used because the IsDisposed case cannot be tested.
            bool IsInterceptable = true;
            IsInterceptable &= !IsDisposed;
            IsInterceptable &= !Source.IsCancellationRequested;
            if (!IsInterceptable)
                return;

            args.Cancel = true;
            Source.Cancel();
        }
    }

    private readonly IConsole Console;
    private readonly CancellationTokenSource Source = new();
    private readonly Lock SourceLock = new();
    private bool IsDisposed;
}
