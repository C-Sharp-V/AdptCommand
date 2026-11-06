namespace CSharpV.Adpt.Command.Test;

using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

[TestFixture]
internal sealed class CommandLineTests
{
    [Test]
    public async Task TestHelp()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, ["--help"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutText, Is.Not.Empty);
        Assert.That(Output.ErrorText, Is.Empty);
    }

    // The command name is that of the tool package built from the same configuration.
    [Test]
    public async Task TestHelpCommandName()
    {
#if DEBUG
        const string ExpectedName = "adpt-debug";
#else
        const string ExpectedName = "adpt";
#endif

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, ["--help"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Has.Member($"Usage: {ExpectedName} [options] <documentation> <contract>"));
    }

    [Test]
    public async Task TestNoArgument()
    {
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, []).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
    }

    [Test]
    public async Task TestMissingContractArgument()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.DocumentationFileName]));
    }

    [Test]
    public async Task TestExtraArgument()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "extra"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [TestCase("--unknown")]
    [TestCase("--unknown -q")]
    [TestCase("--unknown --quiet-errors")]
    [TestCase("--display-altered-methods")]
    [TestCase("--display-altered-members")]
    public async Task TestUnknownOption(string options)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, .. options.Split(' ')]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [Test]
    public async Task TestMisspelledOption()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--verbos"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorLines.Skip(1), Is.EqualTo([string.Empty, "Did you mean this?", "    verbose"]));
    }

    [Test]
    public async Task TestUnknownOptionWithoutSuggestion()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--zzzzzzzzzzzzzzzz"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorLines, Has.Count.EqualTo(1));
    }

    [TestCase("--max-pattern-to-display=abc")]
    [TestCase("--max-pattern-to-display=1.5")]
    [TestCase("--max-pattern-to-display=abc -q")]
    public async Task TestMaxPatternNotNumber(string options)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, .. options.Split(' ')]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Is.Not.Empty);
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [TestCase("--max-pattern-to-display=-1")]
    [TestCase("--max-pattern-to-display=-1 -q")]
    [TestCase("--max-pattern-to-display=-1 --quiet-errors")]
    public async Task TestMaxPatternNegative(string options)
    {
        const string Expected = "Invalid Max Pattern value.";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, .. options.Split(' ')]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Does.StartWith(Expected));
        Assert.That(Folder.Exists(Sample.ContractFileName), Is.False);
    }

    [Test]
    public async Task TestMaxPatternCheckedBeforeFiles()
    {
        const string Expected = "Invalid Max Pattern value.";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--max-pattern-to-display=-1"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidCommandLine));
        Assert.That(Output.ErrorText, Does.StartWith(Expected));
    }
}
