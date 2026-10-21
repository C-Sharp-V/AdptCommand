namespace CSharpV.Adpt.Command.Test;

using System;
using System.Linq;
using NUnit.Framework;

[TestFixture]
internal sealed class QuietWarningsTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string ReadSignature = "Read(System.String)";
    private const string SkippedFullName = $"{TypeFullName}.Initialize(=FUNC:System.Void(System.Int32))";
    private const string Warning = $"Unsupported method signature in '{SkippedFullName}', the method is skipped.";
    private const string AlteredMethod = $"{TypeFullName}.{ReadSignature}.";
    private const string Pattern = """Pattern '<paramref name="|P1|"/> is null.' found 1 time(s).""";

    private static readonly string[] Stats =
    [
        "Number of methods: 1.",
        "Number of patterns converted: 1.",
        "Number of patterns not converted: 0.",
        "Number of methods for which at least one pattern was converted: 1.",
        "Number of methods for which all patterns were converted: 1.",
    ];

    [Test]
    public void TestWarningDisplayedWithoutOption()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Arguments);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo([Warning, Pattern, .. Stats]));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [TestCase("-w")]
    [TestCase("--quiet-warnings")]
    public void TestWarningHidden(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [.. Arguments, option]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo([Pattern, .. Stats]));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public void TestOtherMessagesDisplayed()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [.. Arguments, "-w", "-a"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo([AlteredMethod, Pattern, .. Stats]));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public void TestWarningHiddenWithVerbose()
    {
        using TestFolder VerboseFolder = new();
        string[] VerboseArguments = CreateArguments(VerboseFolder);
        using TestFolder QuietFolder = new();
        string[] QuietArguments = CreateArguments(QuietFolder);

        using TestConsole VerboseOutput = new();
        int VerboseCode = Program.Run(VerboseOutput, [.. VerboseArguments, "-v"]);
        using TestConsole QuietOutput = new();
        int QuietCode = Program.Run(QuietOutput, [.. QuietArguments, "-v", "-w"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(VerboseCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(QuietCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(VerboseOutput.OutLines, Does.Contain(Warning));
        Assert.That(QuietOutput.OutLines, Is.EqualTo(VerboseOutput.OutLines.Where(p => p != Warning)));
        Assert.That(QuietOutput.ErrorText, Is.Empty);
    }

    [Test]
    public void TestErrorDisplayed()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);

        using TestConsole Output = new();
        int Code = Program.Run(Output, [DocumentationPath, Folder.GetPath(Sample.ContractFileName), "-w"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Output.ErrorLines, Is.EqualTo([$"File '{DocumentationPath}' does not exist."]));
    }

    private static string[] CreateArguments(TestFolder folder)
    {
        const string Documentation = $"""
            <?xml version="1.0"?>
            <doc>
                <assembly>
                    <name>{Sample.AssemblyName}</name>
                </assembly>
                <members>
                    <member name="T:{TypeFullName}">
                        <summary>
                        A file reader.
                        </summary>
                    </member>
                    <member name="M:{TypeFullName}.{ReadSignature}">
                        <param name="text">The text.</param>
                        <exception cref="T:System.ArgumentNullException"><paramref name="text"/> is null.</exception>
                    </member>
                    <member name="M:{SkippedFullName}">
                        <param name="callback">The callback.</param>
                        <exception cref="T:System.ArgumentNullException"><paramref name="callback"/> is null.</exception>
                    </member>
                </members>
            </doc>
            """;

        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, Documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
