namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using McMaster.Extensions.CommandLineUtils;

internal sealed class TestConsole : IConsole, IDisposable
{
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
    #endregion

    public event ConsoleCancelEventHandler? CancelKeyPress
    {
        add { }
        remove { }
    }

    public void ResetColor()
    {
    }

    public void Dispose()
    {
        OutWriter.Dispose();
        ErrorWriter.Dispose();
    }

    private static string[] SplitLines(string text)
    {
        if (text.Length == 0)
            return [];

        string Trimmed = text.EndsWith(Environment.NewLine, StringComparison.Ordinal) ? text[..^Environment.NewLine.Length] : text;
        return Trimmed.Split(Environment.NewLine);
    }

    private readonly StringWriter OutWriter = new(CultureInfo.InvariantCulture);
    private readonly StringWriter ErrorWriter = new(CultureInfo.InvariantCulture);
}
