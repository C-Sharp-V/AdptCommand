namespace CSharpV.Adpt.Command.Test;

using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;

[TestFixture]
internal sealed class FileCheckTests
{
    [Test]
    public async Task TestNoDocumentationFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"File '{DocumentationPath}' does not exist.")));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.Empty);
    }

    [TestCase("-q")]
    [TestCase("--quiet-errors")]
    public async Task TestNoDocumentationFileQuiet(string option)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, option]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public async Task TestDocumentationPathIsDirectory()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        _ = Directory.CreateDirectory(DocumentationPath);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"File '{DocumentationPath}' does not exist.")));
    }

    [Test]
    public async Task TestCannotCreateContractFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Path.Combine(Folder.GetPath("Missing"), Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotCreateContractFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to create file '{ContractPath}'.")));
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public async Task TestContractPathIsDirectory()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        _ = Directory.CreateDirectory(ContractPath);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotCreateContractFile));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to create file '{ContractPath}'.")));
    }

    [Test]
    public async Task TestCannotCreateContractFileQuiet()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Path.Combine(Folder.GetPath("Missing"), Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "-q"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.CannotCreateContractFile));
        Assert.That(Output.ErrorText, Is.Empty);
    }
}
