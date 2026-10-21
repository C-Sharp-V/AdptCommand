namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using McMaster.Extensions.CommandLineUtils;

internal sealed class TestConsole : IConsole, IDisposable
{
    #region Init
    public TestConsole()
    {
        OutWriter = new(OnOutLine);
    }
    #endregion

    #region Properties
    public TextWriter Out => OutWriter;

    public TextWriter Error => ErrorWriter;

    public TextReader In => TextReader.Null;

    public bool IsInputRedirected => true;

    public bool IsOutputRedirected => true;

    public bool IsErrorRedirected => true;

    public ConsoleColor ForegroundColor { get; set; }

    public ConsoleColor BackgroundColor { get; set; }

    public string OutText => OutWriter.ToString();

    public string ErrorText => ErrorWriter.ToString();

    public IReadOnlyList<string> OutLines => SplitLines(OutText);

    public IReadOnlyList<string> ErrorLines => SplitLines(ErrorText);

    // When true, Ctrl+C is pressed once, as soon as the first handler subscribes to CancelKeyPress.
    public bool IsCancelKeyPressedOnSubscribe { get; init; }

    // When not empty, Ctrl+C is pressed after this line is written to Out.
    public string CancelKeyLine { get; init; } = string.Empty;

    // When not null, this exception is thrown after ExceptionLine is written to Out.
    public Exception? LineException { get; init; }

    public string ExceptionLine { get; init; } = string.Empty;

    public int HandlerCount => HandlerList.Count;

    // The value of ConsoleCancelEventArgs.Cancel after each press, in order.
    public IReadOnlyList<bool> InterceptionList => PressResultList;
    #endregion

    public event ConsoleCancelEventHandler? CancelKeyPress
    {
        add
        {
            if (value is null)
                return;

            HandlerList.Add(value);

            if (IsCancelKeyPressedOnSubscribe && HandlerList.Count == 1)
                _ = PressCancelKey(ConsoleSpecialKey.ControlC);
        }
        remove
        {
            if (value is not null)
                _ = HandlerList.Remove(value);
        }
    }

    // Returns the value of ConsoleCancelEventArgs.Cancel after all handlers have been called.
    public bool PressCancelKey(ConsoleSpecialKey key)
    {
        ConsoleCancelEventArgs Args = CreateCancelEventArgs(key);

        foreach (ConsoleCancelEventHandler Handler in HandlerList.ToArray())
            Handler(this, Args);

        PressResultList.Add(Args.Cancel);
        return Args.Cancel;
    }

    public void ResetColor()
    {
    }

    public void Dispose()
    {
        OutWriter.Dispose();
        ErrorWriter.Dispose();
    }

    private void OnOutLine(string line)
    {
        if (CancelKeyLine.Length > 0 && line == CancelKeyLine)
            _ = PressCancelKey(ConsoleSpecialKey.ControlC);

        if (LineException is not null && line == ExceptionLine)
            throw LineException;
    }

    // The constructor of ConsoleCancelEventArgs is internal: only the runtime creates instances.
    private static ConsoleCancelEventArgs CreateCancelEventArgs(ConsoleSpecialKey key)
    {
        object? Instance = Activator.CreateInstance(typeof(ConsoleCancelEventArgs), BindingFlags.Instance | BindingFlags.NonPublic, binder: null, args: [key], culture: null);
        return Instance as ConsoleCancelEventArgs ?? throw new InvalidOperationException("Unable to create an instance of ConsoleCancelEventArgs.");
    }

    private static string[] SplitLines(string text)
    {
        if (text.Length == 0)
            return [];

        string Trimmed = text.EndsWith(Environment.NewLine, StringComparison.Ordinal) ? text[..^Environment.NewLine.Length] : text;
        return Trimmed.Split(Environment.NewLine);
    }

    private readonly LineNotifyingWriter OutWriter;
    private readonly StringWriter ErrorWriter = new(CultureInfo.InvariantCulture);
    private readonly List<ConsoleCancelEventHandler> HandlerList = [];
    private readonly List<bool> PressResultList = [];
}
