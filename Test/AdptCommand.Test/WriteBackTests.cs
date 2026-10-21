namespace CSharpV.Adpt.Command.Test;

using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;

[TestFixture]
internal sealed class WriteBackTests
{
    [Test]
    public async Task TestWriteFailed()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);
        File.SetAttributes(ContractPath, FileAttributes.ReadOnly);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.WriteContractError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to write file '{ContractPath}'.")));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.ContractFileName, Sample.DocumentationFileName]));
    }

    [Test]
    public async Task TestWriteFailedQuiet()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);
        File.SetAttributes(ContractPath, FileAttributes.ReadOnly);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "-q"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.WriteContractError));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.ContractFileName, Sample.DocumentationFileName]));
    }

    [Test]
    public async Task TestNoTemporaryFileLeft()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.ContractFileName, Sample.DocumentationFileName]));
    }
}
