namespace CSharpV.Adpt.Command.Test;

using System;
using System.Linq;
using NUnit.Framework;

[TestFixture]
internal sealed class CommandLineTests
{
    [Test]
    public void TestHelp()
    {
        using TestConsole Output = new();
        int Code = Program.Run(Output, ["--help"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutText, Is.Not.Empty);
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public void TestNoArgument()
    {
        using TestConsole Output = new();
        int Code = Program.Run(Output, []);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
    }

    [Test]
    public void TestMissingContractArgument()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.DocumentationFileName]));
    }

    [Test]
    public void TestExtraArgument()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "extra"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [TestCase("--unknown")]
    [TestCase("--unknown -q")]
    [TestCase("--unknown --quiet-errors")]
    public void TestUnknownOption(string options)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, .. options.Split(' ')]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [Test]
    public void TestMisspelledOption()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "--verbos"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorLines.Skip(1), Is.EqualTo([string.Empty, "Did you mean this?", "    verbose"]));
    }

    [Test]
    public void TestUnknownOptionWithoutSuggestion()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "--zzzzzzzzzzzzzzzz"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorLines, Has.Count.EqualTo(1));
    }

    [TestCase("--max-pattern-to-display=abc")]
    [TestCase("--max-pattern-to-display=1.5")]
    [TestCase("--max-pattern-to-display=abc -q")]
    public void TestMaxPatternNotNumber(string options)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, .. options.Split(' ')]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [TestCase("--max-pattern-to-display=-1")]
    [TestCase("--max-pattern-to-display=-1 -q")]
    [TestCase("--max-pattern-to-display=-1 --quiet-errors")]
    public void TestMaxPatternNegative(string options)
    {
        const string Expected = "Invalid Max Pattern value.";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, .. options.Split(' ')]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Does.StartWith(Expected));
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [Test]
    public void TestMaxPatternCheckedBeforeFiles()
    {
        const string Expected = "Invalid Max Pattern value.";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, ContractPath, "--max-pattern-to-display=-1"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Does.StartWith(Expected));
    }
}
