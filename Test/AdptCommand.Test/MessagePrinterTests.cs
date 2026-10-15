namespace CSharpV.Adpt.Command.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal sealed class MessagePrinterTests
{
    private const string ExceptionMessage = "Test exception message.";

    [Test]
    public void TestExceptionMessagePrinted()
    {
        using TestConsole Output = new();
        MessagePrinter Printer = new(Output, isVerbose: false, isQuietErrors: false);

        Printer.PrintException(new InvalidOperationException(ExceptionMessage));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Output.ErrorLines, Is.EqualTo([ExceptionMessage]));
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public void TestExceptionMessagePrintedVerbose()
    {
        using TestConsole Output = new();
        MessagePrinter Printer = new(Output, isVerbose: true, isQuietErrors: false);

        Printer.PrintException(new InvalidOperationException(ExceptionMessage));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Output.OutLines, Is.EqualTo([ExceptionMessage]));
        Assert.That(Output.ErrorText, Is.Empty);
    }
}
