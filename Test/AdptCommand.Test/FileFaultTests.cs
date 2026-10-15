namespace CSharpV.Adpt.Command.Test;

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

[TestFixture]
internal sealed class FileFaultTests
{
    private const string TemporaryExtension = ".tmp";
    private const string InitializationError = "Unable to initialize the default contract.";

    [Test]
    public void TestContractInitFailed()
    {
        FaultyFileOperations Files = new() { IsOpenWriteFailing = (p, mode) => mode == FileMode.Truncate };

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Files, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ContractInitFailed));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines(InitializationError)));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.DocumentationFileName]));
    }

    [Test]
    public void TestContractInitFailedQuiet()
    {
        FaultyFileOperations Files = new() { IsOpenWriteFailing = (p, mode) => mode == FileMode.Truncate };

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Files, [DocumentationPath, ContractPath, "-q"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ContractInitFailed));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.DocumentationFileName]));
    }

    [Test]
    public void TestContractInitFailedDeleteFailed()
    {
        FaultyFileOperations Files = new()
        {
            IsOpenWriteFailing = (p, mode) => mode == FileMode.Truncate,
            IsDeleteFailing = p => true,
        };

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Files, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ContractInitFailed));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines(InitializationError)));
        Assert.That(Folder.ReadBytes(Sample.ContractFileName), Is.Empty);
    }

    [Test]
    public void TestTemporaryFileNotCreated()
    {
        FaultyFileOperations Files = new() { IsOpenWriteFailing = (p, mode) => p.EndsWith(TemporaryExtension, StringComparison.Ordinal) };

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Files, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.WriteContractError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to write file '{ContractPath}'.")));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.ContractFileName, Sample.DocumentationFileName]));
    }

    [Test]
    public void TestReplaceFailed()
    {
        FaultyFileOperations Files = new() { IsMoveFailing = p => true };

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Files, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.WriteContractError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to write file '{ContractPath}'.")));
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.ContractFileName, Sample.DocumentationFileName]));
    }

    [Test]
    public void TestReplaceFailedDeleteFailed()
    {
        FaultyFileOperations Files = new()
        {
            IsMoveFailing = p => true,
            IsDeleteFailing = p => true,
        };

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Files, [DocumentationPath, ContractPath]);
        string[] TemporaryFileNames = [.. Folder.GetFileNames().Where(p => p.EndsWith(TemporaryExtension, StringComparison.Ordinal))];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.WriteContractError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to write file '{ContractPath}'.")));
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
        Assert.That(TemporaryFileNames, Has.Length.EqualTo(1));
        Assert.That(TemporaryFileNames[0], Does.StartWith($"{Sample.ContractFileName}."));
    }
}
