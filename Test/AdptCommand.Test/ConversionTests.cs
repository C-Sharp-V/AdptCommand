namespace CSharpV.Adpt.Command.Test;

using System;
using System.Linq;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class ConversionTests
{
    private const string DocumentationFileName = "Sample.Text.xml";
    private const string AssemblyFileName = "Sample.Text.dll";
    private const string ContractFileName = "Sample.Text.json";
    private const string ContractVersion = "0.9.0";

    private static readonly string[] AlteredMethods =
    [
        "Sample.Text.TextBuffer.#ctor(System.String).",
        "Sample.Text.TextBuffer.Copy(System.String,System.Int32,System.Int32).",
        "Sample.Text.TextBuffer.SetClass(System.String).",
        "Sample.Text.TextBuffer.op_Addition(Sample.Text.TextBuffer,Sample.Text.TextBuffer).",
        "Sample.Text.TextBuffer.Enumerator.Reset(System.Int32).",
        "Sample.Text.TextBuffer.Insert(System.Int32,System.String).",
        "Sample.Text.TextBuffer.op_Implicit(Sample.Text.TextBuffer)~System.String.",
        "Sample.Text.TextBuffer.System#IDisposable#Dispose.",
        "Sample.Text.TextBuffer.System#IComparable{Sample#Text#TextBuffer}#CompareTo(Sample.Text.TextBuffer).",
        "Sample.Text.Cache`1.GetOrAdd``1(`0,System.Func{`0,``0}).",
        "Sample.Text.Cache`1.Entry`1.Set(`0,`1).",
        "Sample.Text.Cache`1.Remove(Sample.Text.Cache{`0}.Entry{System.String}).",
        "Sample.Text.IReader.Read(System.Int32).",
        "Sample.Text.FileReader.Read(System.Int32).",
    ];

    private static readonly string[] Patterns =
    [
        """Pattern '<paramref name="|P1|"/> is null.' found 9 time(s).""",
        """Pattern '<paramref name="|P2|"/> is null.' found 3 time(s).""",
        """Pattern '<paramref name="|P1|"/> is negative or zero.' found 2 time(s).""",
        """Pattern 'The sum of <paramref name="|P2|"/> and <paramref name="|P3|"/> is larger than the <paramref name="|P1|"/> length.' found 1 time(s).""",
        """Pattern '<paramref name="|P2|"/> or <paramref name="|P3|"/> is negative.' found 1 time(s).""",
        """Pattern '<paramref name="|P1|"/> must be a valid identifier.' found 1 time(s).""",
    ];

    private static readonly string[] Stats =
    [
        "Number of methods: 17.",
        "Number of patterns converted: 16.",
        "Number of patterns not converted: 1.",
        "Number of methods for which at least one pattern was converted: 12.",
        "Number of methods for which all patterns were converted: 12.",
    ];

    [Test]
    public async Task TestDefaultOutput()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(Patterns.Concat(Stats)));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [TestCase("-v")]
    [TestCase("--verbose")]
    [TestCase("-q")]
    [TestCase("--quiet-errors")]
    [TestCase("-w")]
    [TestCase("--quiet-warnings")]
    public async Task TestOutputUnchangedByOption(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, option]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(Patterns.Concat(Stats)));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [TestCase("-a")]
    [TestCase("--display-altered-methods")]
    public async Task TestDisplayAlteredMethods(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, option]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(AlteredMethods.Concat(Patterns).Concat(Stats)));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(6)]
    [TestCase(10)]
    [TestCase(int.MaxValue)]
    public async Task TestMaxPatternToDisplay(int maxPatternToDisplay)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, $"--max-pattern-to-display={maxPatternToDisplay}"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(Patterns.Take(maxPatternToDisplay).Concat(Stats)));
    }

    [Test]
    public async Task TestMaxPatternToDisplaySeparateValue()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, "--max-pattern-to-display", "1"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(Patterns.Take(1).Concat(Stats)));
    }

    [TestCase("-n")]
    [TestCase("--no-stats")]
    public async Task TestNoStats(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, option]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(Patterns));
    }

    [Test]
    public async Task TestNoOutput()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, "--max-pattern-to-display=0", "-n", "-q"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestUpdatedContract()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);
        AssemblyContract Expected = Sample.ReadContract(Sample.Wrap(TestDataLoader.LoadText(TestDataLoader.RealisticExpected)));
        string ExpectedHash = Sample.ComputeHash(Folder.ReadBytes(DocumentationFileName));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(ContractFileName));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Contract.Name, Is.EqualTo(Expected.Name));
        Assert.That(Contract.Version, Is.EqualTo(ContractVersion));
        Assert.That(Contract.Hash, Is.EqualTo(ExpectedHash));
        Assert.That(Contract.Namespaces, Is.EqualTo(Expected.Namespaces));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([ContractFileName, DocumentationFileName]));
    }

    [Test]
    public async Task TestVersionFromAssembly()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);
        Sample.CopyApplicationAssembly(Folder, AssemblyFileName);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(ContractFileName));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Contract.Version, Is.EqualTo(Sample.ApplicationVersion));
    }

    [Test]
    public async Task TestWrittenLayout()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        byte[] Content = Folder.ReadBytes(ContractFileName);
        string Text = Sample.Utf8NoBom.GetString(Content);
        string ContractText = Sample.SerializeContract(Sample.ReadContract(Text));
        string Expected = string.Join(Environment.NewLine,
                                      "{",
                                      $"  \"FormatVersion\": \"{Sample.FormatVersion}\",",
                                      $"  \"Contract\": {ContractText}",
                                      "}");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Content[0], Is.EqualTo((byte)'{'));
        Assert.That(Text, Is.EqualTo(Expected));
        Assert.That(Sample.ReadFormatVersion(Text), Is.EqualTo(Sample.FormatVersion));
    }

    [Test]
    public async Task TestSecondRun()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole FirstOutput = new();
        int FirstCode = await Program.RunAsync(FirstOutput, Arguments).ConfigureAwait(false);
        string FirstContent = Folder.ReadText(ContractFileName);

        using TestConsole SecondOutput = new();
        int SecondCode = await Program.RunAsync(SecondOutput, Arguments).ConfigureAwait(false);
        string SecondContent = Folder.ReadText(ContractFileName);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondContent, Is.EqualTo(FirstContent));
        Assert.That(SecondOutput.ErrorText, Is.Empty);
    }

    private static string[] CreateRealistic(TestFolder folder)
    {
        string DocumentationPath = folder.WriteText(DocumentationFileName, TestDataLoader.LoadText(TestDataLoader.RealisticDocumentation));
        string ContractPath = folder.WriteText(ContractFileName, Sample.Wrap(TestDataLoader.LoadText(TestDataLoader.RealisticContract)));

        return [DocumentationPath, ContractPath];
    }
}
