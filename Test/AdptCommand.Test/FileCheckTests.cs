namespace CSharpV.Adpt.Command.Test;

using System;
using System.IO;
using NUnit.Framework;

[TestFixture]
internal sealed class FileCheckTests
{
    [Test]
    public void TestNoDocumentationFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"File '{DocumentationPath}' does not exist.")));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.Empty);
    }

    [TestCase("-q")]
    [TestCase("--quiet-errors")]
    public void TestNoDocumentationFileQuiet(string option)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, option]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public void TestDocumentationPathIsDirectory()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        _ = Directory.CreateDirectory(DocumentationPath);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"File '{DocumentationPath}' does not exist.")));
    }

    [Test]
    public void TestCannotCreateContractFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Path.Combine(Folder.GetPath("Missing"), Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotCreateContractFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to create file '{ContractPath}'.")));
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public void TestContractPathIsDirectory()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        _ = Directory.CreateDirectory(ContractPath);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotCreateContractFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to create file '{ContractPath}'.")));
    }

    [Test]
    public void TestCannotCreateContractFileQuiet()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Path.Combine(Folder.GetPath("Missing"), Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "-q"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotCreateContractFile));
        Assert.That(Output.ErrorText, Is.Empty);
    }
}
