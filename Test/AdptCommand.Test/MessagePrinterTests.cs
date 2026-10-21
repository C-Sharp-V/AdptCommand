namespace CSharpV.Adpt.Command.Test;

using System;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

[TestFixture]
internal sealed class MessagePrinterTests
{
    private const string ExceptionMessage = "Test exception message.";
    private const string Message = "Test message.";

    [TestCase(LogLevel.Trace, false, false, false)]
    [TestCase(LogLevel.Trace, true, false, true)]
    [TestCase(LogLevel.Trace, true, true, true)]
    [TestCase(LogLevel.Debug, true, true, true)]
    [TestCase(LogLevel.Information, false, true, true)]
    [TestCase(LogLevel.Warning, false, false, true)]
    [TestCase(LogLevel.Warning, true, false, true)]
    [TestCase(LogLevel.Warning, false, true, false)]
    [TestCase(LogLevel.Warning, true, true, false)]
    public void TestMessagePrintedOnOut(LogLevel level, bool isVerbose, bool isQuietWarnings, bool isPrinted)
    {
        using TestConsole Output = new();
        MessagePrinter Printer = new(Output, isVerbose, isQuietErrors: false, isQuietWarnings);

        Printer.Print(level, Message);
        string[] Expected = isPrinted ? [Message] : [];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Output.OutLines, Is.EqualTo(Expected));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [TestCase(LogLevel.Error)]
    [TestCase(LogLevel.Critical)]
    public void TestErrorPrintedWithQuietWarnings(LogLevel level)
    {
        using TestConsole Output = new();
        MessagePrinter Printer = new(Output, isVerbose: false, isQuietErrors: false, isQuietWarnings: true);

        Printer.Print(level, Message);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Output.ErrorLines, Is.EqualTo([Message]));
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public void TestExceptionMessagePrinted()
    {
        using TestConsole Output = new();
        MessagePrinter Printer = new(Output, isVerbose: false, isQuietErrors: false, isQuietWarnings: false);

        Printer.PrintException(new InvalidOperationException(ExceptionMessage));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Output.ErrorLines, Is.EqualTo([ExceptionMessage]));
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public void TestExceptionMessagePrintedVerbose()
    {
        using TestConsole Output = new();
        MessagePrinter Printer = new(Output, isVerbose: true, isQuietErrors: false, isQuietWarnings: false);

        Printer.PrintException(new InvalidOperationException(ExceptionMessage));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Output.OutLines, Is.EqualTo([ExceptionMessage]));
        Assert.That(Output.ErrorText, Is.Empty);
    }
}
