namespace CSharpV.Adpt.Command.Test;

using System;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class ContractCreationTests
{
    [TestCase(Sample.DocumentationFileName, Sample.AssemblyName)]
    [TestCase("My.Library.xml", "My.Library")]
    [TestCase("NoExtension", "NoExtension")]
    public async Task TestNewContractContent(string documentationFileName, string expectedName)
    {
        const string ContractFileName = "New.json";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(documentationFileName, Sample.NoAssemblyNameDocumentation);
        string ContractPath = Folder.GetPath(ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines(Sample.NoAssemblyNameError)));
        Assert.That(Folder.ReadBytes(ContractFileName), Is.EqualTo(Sample.Utf8NoBom.GetBytes(ExpectedNewContract(expectedName, string.Empty))));
    }

    [Test]
    public async Task TestNewContractVersionFromAssembly()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NoAssemblyNameDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        Sample.CopyApplicationAssembly(Folder, Sample.AssemblyFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(ExpectedNewContract(Sample.AssemblyName, Sample.ApplicationVersion)));
    }

    [Test]
    public async Task TestNewContractInvalidAssembly()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NoAssemblyNameDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        _ = Folder.WriteText(Sample.AssemblyFileName, "This is not an assembly.");

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(ExpectedNewContract(Sample.AssemblyName, string.Empty)));
    }

    [Test]
    public async Task TestNewContractIgnoresExeAssembly()
    {
        const string ExeFileName = $"{Sample.AssemblyName}.exe";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.NoAssemblyNameDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        Sample.CopyApplicationAssembly(Folder, ExeFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(ExpectedNewContract(Sample.AssemblyName, string.Empty)));
    }

    [Test]
    public async Task TestNewContractConversion()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        Sample.CopyApplicationAssembly(Folder, Sample.AssemblyFileName);
        string ExpectedHash = Sample.ComputeHash(Folder.ReadBytes(Sample.DocumentationFileName));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(Sample.EmptyStats));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Contract.Name, Is.EqualTo(Sample.AssemblyName));
        Assert.That(Contract.Version, Is.EqualTo(Sample.ApplicationVersion));
        Assert.That(Contract.Hash, Is.EqualTo(ExpectedHash));
        Assert.That(Contract.Namespaces, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.AssemblyFileName, Sample.ContractFileName, Sample.DocumentationFileName]));
    }

    private static string ExpectedNewContract(string name, string version)
        => string.Join(Environment.NewLine,
                       "{",
                       $"  \"FormatVersion\": \"{Sample.FormatVersion}\",",
                       "  \"Contract\": {",
                       "    \"Hash\": \"\",",
                       $"    \"Name\": \"{name}\",",
                       $"    \"Version\": \"{version}\",",
                       "    \"Namespaces\": []",
                       "  }",
                       "}");
}
