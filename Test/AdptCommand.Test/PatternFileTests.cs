namespace CSharpV.Adpt.Command.Test;

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Adpt.Core;
using NUnit.Framework;

[TestFixture]
internal sealed class PatternFileTests
{
    private const string PatternFileName = "Patterns.json";
    private const string PatternFormatVersion = "1.0";
    private const string EmptyPatternFile = $$"""{"FormatVersion":"{{PatternFormatVersion}}","Patterns":[]}""";

    private static readonly string[] EmptyListStats =
    [
        "Number of methods: 17.",
        "Number of properties: 1.",
        "Number of patterns converted: 0.",
        "Number of patterns not converted: 17.",
        "Number of methods for which at least one pattern was converted: 0.",
        "Number of methods for which all patterns were converted: 0.",
    ];

    [Test]
    public async Task TestDefaultPatternsLoad()
    {
        PatternList Patterns = await Program.LoadDefaultPatternsAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(Patterns.Count, Is.EqualTo(198));
    }

    [Test]
    public async Task TestPatternsReplaceDefault()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);
        string PatternPath = Folder.WriteText(PatternFileName, EmptyPatternFile);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, "--patterns", PatternPath, "--max-pattern-to-display=0"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(EmptyListStats));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestPatternsWithEqualSign()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);
        string PatternPath = Folder.WriteText(PatternFileName, EmptyPatternFile);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, $"--patterns={PatternPath}", "--max-pattern-to-display=0"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(EmptyListStats));
    }

    // The entry is written with its placeholders in another order than the canonical one, and is renumbered when loaded.
    [Test]
    public async Task TestNonCanonicalEntry()
    {
        const string Pattern = """The sum of <paramref name=\"|P2|\"/> and <paramref name=\"|P3|\"/> is larger than the <paramref name=\"|P1|\"/> length.""";
        const string Condition = "|P2| + |P3| <= |P1|.Length";
        const string PatternFile = $$"""{"FormatVersion":"{{PatternFormatVersion}}","Patterns":[{"Pattern":"{{Pattern}}","Condition":"{{Condition}}"}]}""";

        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);
        string PatternPath = Folder.WriteText(PatternFileName, PatternFile);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, "--patterns", PatternPath, "--max-pattern-to-display=0"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Has.Member("Number of patterns converted: 1."));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestMissingPatternFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        string PatternPath = Folder.GetPath(PatternFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.PatternFileError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to open file '{PatternPath}'.")));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([Sample.DocumentationFileName]));
    }

    [Test]
    public async Task TestLockedPatternFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);
        string PatternPath = Folder.WriteText(PatternFileName, EmptyPatternFile);

        using FileStream Lock = new(PatternPath, FileMode.Open, FileAccess.Read, FileShare.None);
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.PatternFileError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unable to open file '{PatternPath}'.")));
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
    }

    [Test]
    public async Task TestPatternFileSharedRead()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);
        string PatternPath = Folder.WriteText(PatternFileName, EmptyPatternFile);

        using FileStream Reader = new(PatternPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestNotJsonPatternFile()
    {
        const string NotJson = "This is not JSON.";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        string PatternPath = Folder.WriteText(PatternFileName, NotJson);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.PatternFileError));
        Assert.That(Output.ErrorLines, Has.Count.EqualTo(1));
        Assert.That(Output.ErrorText, Does.StartWith($"File '{PatternPath}' is not a valid pattern file: "));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([PatternFileName, Sample.DocumentationFileName]));
    }

    [Test]
    public async Task TestUnsupportedPatternFileVersion()
    {
        const string UnsupportedVersion = "2.0";
        const string PatternFile = $$"""{"FormatVersion":"{{UnsupportedVersion}}","Patterns":[]}""";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        string PatternPath = Folder.WriteText(PatternFileName, PatternFile);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.PatternFileError));
        Assert.That(Output.ErrorLines, Is.EqualTo([$"File '{PatternPath}' is not a valid pattern file: Unsupported pattern file format version '{UnsupportedVersion}'."]));
    }

    [Test]
    public async Task TestInvalidEntries()
    {
        const string Pattern = """<paramref name=\"|P1|\"/> is null.""";
        const string Condition = "|P1| is not null";
        const string PatternFile = $$"""
            {
              "FormatVersion": "{{PatternFormatVersion}}",
              "Patterns": [
                { "Pattern": "  ", "Condition": "{{Condition}}" },
                { "Pattern": "{{Pattern}}", "Condition": "{{Condition}}" },
                { "Pattern": "{{Pattern}}", "Condition": "{{Condition}}" }
              ]
            }
            """;

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        string PatternPath = Folder.WriteText(PatternFileName, PatternFile);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.PatternFileError));
        Assert.That(Output.ErrorLines, Is.EqualTo(
        [
            "Patterns[0]: the pattern is empty.",
            "Patterns[2]: the pattern is the same as in Patterns[1].",
            $"File '{PatternPath}' contains invalid patterns.",
        ]));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.GetFileNames(), Is.EqualTo([PatternFileName, Sample.DocumentationFileName]));
    }

    [TestCase("-q")]
    [TestCase("--quiet-errors")]
    public async Task TestInvalidPatternFileQuiet(string option)
    {
        const string UnsupportedVersion = "2.0";
        const string PatternFile = $$"""{"FormatVersion":"{{UnsupportedVersion}}","Patterns":[]}""";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        string PatternPath = Folder.WriteText(PatternFileName, PatternFile);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath, option]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.PatternFileError));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutText, Is.Empty);
    }

    [Test]
    public async Task TestCanceledWhileLoadingPatternFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        string PatternPath = Folder.WriteText(PatternFileName, EmptyPatternFile);

        using TestConsole Output = new() { IsCancelKeyPressedOnSubscribe = true };
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.ErrorLines, Is.EqualTo(["Operation canceled."]));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([PatternFileName, Sample.DocumentationFileName]));
    }

    private static string[] CreateRealistic(TestFolder folder)
    {
        string DocumentationPath = folder.WriteText("Sample.Text.xml", TestDataLoader.LoadText(TestDataLoader.RealisticDocumentation));
        string ContractPath = folder.WriteText("Sample.Text.json", Sample.Wrap(TestDataLoader.LoadText(TestDataLoader.RealisticContract)));

        return [DocumentationPath, ContractPath];
    }
}
