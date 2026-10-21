namespace CSharpV.Adpt.Command;

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.Extensions.Logging;

/// <summary>
/// Prints the messages of the application and of the library on the console.
/// </summary>
/// <param name="console">The console that receives the messages.</param>
/// <param name="isVerbose">A value indicating whether messages of all levels are printed.</param>
/// <param name="isQuietErrors">A value indicating whether error messages are not printed.</param>
/// <param name="isQuietWarnings">A value indicating whether warning messages are not printed.</param>
internal sealed class MessagePrinter(IConsole console, bool isVerbose, bool isQuietErrors, bool isQuietWarnings)
{
    /// <summary>
    /// Prints a message, on <c>stderr</c> for errors and on <c>stdout</c> otherwise.
    /// </summary>
    /// <param name="level">The message level.</param>
    /// <param name="message">The message.</param>
    internal void Print(LogLevel level, string message)
    {
        if (level >= LogLevel.Error)
        {
            if (!isQuietErrors)
                console.Error.WriteLine(message);
        }
        else if (IsPrintedOnOut(level))
        {
            console.Out.WriteLine(message);
        }
    }

    /// <summary>
    /// Prints a message sent by the library, unless cancellation is requested.
    /// </summary>
    /// <param name="level">The message level.</param>
    /// <param name="message">The message.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A completed task, or a canceled task if cancellation is requested.</returns>
    // Returning a canceled task lets the library observe a cancellation even when the callback is its only async call.
    internal Task PrintAsync(LogLevel level, string message, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        Print(level, message);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Prints an error message.
    /// </summary>
    /// <param name="message">The message.</param>
    internal void PrintError(string message)
        => Print(LogLevel.Error, message);

    /// <summary>
    /// Prints the message and stack trace of an exception, on <c>stdout</c> in verbose mode and on <c>stderr</c> otherwise.
    /// </summary>
    /// <param name="exception">The exception.</param>
    internal void PrintException(Exception exception)
    {
        TextWriter? Writer = isVerbose
            ? console.Out
            : isQuietErrors ? null : console.Error;

        if (Writer is null)
            return;

        Writer.WriteLine(exception.Message);

        if (exception.StackTrace is string StackTrace)
            Writer.WriteLine(StackTrace);
    }

    private bool IsPrintedOnOut(LogLevel level)
        => level == LogLevel.Warning
            ? !isQuietWarnings
            : isVerbose || level >= LogLevel.Information;
}
