namespace CSharpV.Adpt.Command.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal sealed class ConversionErrorTests
{
    private const string DocumentationReadError = "The documentation cannot be read: ";
    private const string ContractDeserializationError = "The code contract cannot be deserialized: ";
    private const string InvalidNamespacesContract = $$"""{"Hash":"","Name":"{{Sample.AssemblyName}}","Version":"","Namespaces":5}""";

    [Test]
    public void TestConversionFailed()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NoAssemblyNameDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines(Sample.NoAssemblyNameError)));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.ContractFileName, Sample.DocumentationFileName]));
    }

    [Test]
    public void TestConversionFailedQuiet()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NoAssemblyNameDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "-q"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public void TestContractNotDeserialized()
    {
        string Envelope = Sample.Wrap(InvalidNamespacesContract);

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Envelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Does.StartWith(ContractDeserializationError));
        Assert.That(Output.ErrorLines, Has.Count.EqualTo(1));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Envelope));
    }

    [Test]
    public void TestExceptionReported()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NotXmlDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Does.StartWith(DocumentationReadError));
        Assert.That(Output.ErrorLines, Has.Count.GreaterThan(1));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.ContractFileName, Sample.DocumentationFileName]));
    }

    [TestCase("-v")]
    [TestCase("--verbose")]
    public void TestExceptionVerbose(string option)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NotXmlDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, option]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Does.StartWith(DocumentationReadError));
        Assert.That(Output.ErrorLines, Has.Count.EqualTo(1));
        Assert.That(Output.OutLines, Has.Count.GreaterThan(1));
    }

    [Test]
    public void TestExceptionQuiet()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NotXmlDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "-q"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public void TestExceptionVerboseQuiet()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NotXmlDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "-v", "-q"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Has.Count.GreaterThan(1));
    }
}
