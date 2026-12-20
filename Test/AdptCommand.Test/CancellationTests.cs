namespace CSharpV.Adpt.Command.Test;

using System;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class CancellationTests
{
    private const string DocumentationFileName = "Sample.Text.xml";
    private const string ContractFileName = "Sample.Text.json";
    private const string CanceledError = "Operation canceled.";
    private const string FirstAlteredMethod = "Sample.Text.TextBuffer.#ctor(System.String).";
    private const string FirstPattern = """Pattern '<paramref name="|P1|"/> is null.' found 12 time(s).""";
    private const string FirstStat = "Number of methods: 17.";
    private const string PatternFileName = "Patterns.json";
    private const string PatternFormatVersion = "1.0";
    private const string EmptyPatternFile = $$"""{"FormatVersion":"{{PatternFormatVersion}}","Patterns":[]}""";

    [Test]
    public async Task TestCanceledBeforeConversion()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out string OriginalContract);

        using TestConsole Output = new() { IsCancelKeyPressedOnSubscribe = true };
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.InterceptionList, Is.EqualTo([true]));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Output.ErrorLines, Is.EqualTo([CanceledError]));
        Assert.That(Folder.ReadText(ContractFileName), Is.EqualTo(OriginalContract));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([ContractFileName, DocumentationFileName]));
    }

    [Test]
    public async Task TestCanceledWhileLoadingPatternsNewContract()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);
        string PatternPath = Folder.WriteText(PatternFileName, EmptyPatternFile);

        using TestConsole Output = new() { IsCancelKeyPressedOnSubscribe = true };
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "--patterns", PatternPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.InterceptionList, Is.EqualTo([true]));
        Assert.That(Output.ErrorLines, Is.EqualTo([CanceledError]));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([PatternFileName, Sample.DocumentationFileName]));
    }

    [Test]
    public async Task TestCanceledDuringConversion()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out string OriginalContract);

        using TestConsole Output = new() { CancelKeyLine = FirstAlteredMethod };
        int Code = await Program.RunAsync(Output, [.. Arguments, "-a"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.InterceptionList, Is.EqualTo([true]));
        Assert.That(Output.OutLines, Is.EqualTo([FirstAlteredMethod]));
        Assert.That(Output.ErrorLines, Is.EqualTo([CanceledError]));
        Assert.That(Folder.ReadText(ContractFileName), Is.EqualTo(OriginalContract));
        Assert.That(Folder.GetFileNames(), Is.EqualTo([ContractFileName, DocumentationFileName]));
    }

    [Test]
    public async Task TestCanceledDuringPatterns()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out _);

        using TestConsole Output = new() { CancelKeyLine = FirstPattern };
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.InterceptionList, Is.EqualTo([true]));
        Assert.That(Output.OutLines, Is.EqualTo([FirstPattern]));
        Assert.That(Output.ErrorLines, Is.EqualTo([CanceledError]));
        Assert.That(ReadHash(Folder), Is.EqualTo(Sample.ComputeHash(Folder.ReadBytes(DocumentationFileName))));
    }

    [Test]
    public async Task TestCanceledDuringStats()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out _);

        using TestConsole Output = new() { CancelKeyLine = FirstStat };
        int Code = await Program.RunAsync(Output, [.. Arguments, "--max-pattern-to-display=0"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.InterceptionList, Is.EqualTo([true]));
        Assert.That(Output.OutLines, Is.EqualTo([FirstStat]));
        Assert.That(Output.ErrorLines, Is.EqualTo([CanceledError]));
        Assert.That(ReadHash(Folder), Is.EqualTo(Sample.ComputeHash(Folder.ReadBytes(DocumentationFileName))));
    }

    // The library does not catch exceptions thrown by the callback while printing, so an OperationCanceledException thrown
    // without a cancellation request propagates like any other exception.
    [Test]
    public async Task TestCancellationExceptionWithoutCancelKey()
    {
        const string Message = "Not a cancellation.";

        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out _);

        using TestConsole Output = new() { LineException = new OperationCanceledException(Message), ExceptionLine = FirstStat };
        await Assert.ThatAsync(() => Program.RunAsync(Output, [.. Arguments, "--max-pattern-to-display=0"]), Throws.TypeOf<OperationCanceledException>().With.Message.EqualTo(Message)).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Output.OutLines, Is.EqualTo([FirstStat]));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.InterceptionList, Is.Empty);
        Assert.That(Output.HandlerCount, Is.Zero);
    }

    [TestCase("-q")]
    [TestCase("--quiet-errors")]
    public async Task TestCanceledQuiet(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out _);

        using TestConsole Output = new() { IsCancelKeyPressedOnSubscribe = true };
        int Code = await Program.RunAsync(Output, [.. Arguments, option]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.InterceptionList, Is.EqualTo([true]));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestCanceledVerbose()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out _);

        using TestConsole Output = new() { IsCancelKeyPressedOnSubscribe = true };
        int Code = await Program.RunAsync(Output, [.. Arguments, "-v"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Canceled));
        Assert.That(Output.InterceptionList, Is.EqualTo([true]));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Output.ErrorLines, Is.EqualTo([CanceledError]));
    }

    [Test]
    public async Task TestHandlerRemovedAfterRun()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder, out _);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.HandlerCount, Is.Zero);
    }

    [Test]
    public void TestFirstControlCIntercepted()
    {
        using TestConsole Output = new();
        using CancelKeyHandler Handler = new(Output);

        bool IsFirstIntercepted = Output.PressCancelKey(ConsoleSpecialKey.ControlC);
        bool IsCanceledAfterFirst = Handler.Token.IsCancellationRequested;
        bool IsSecondIntercepted = Output.PressCancelKey(ConsoleSpecialKey.ControlC);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsFirstIntercepted, Is.True);
        Assert.That(IsCanceledAfterFirst, Is.True);
        Assert.That(IsSecondIntercepted, Is.False);
    }

    [Test]
    public void TestControlBreakNotIntercepted()
    {
        using TestConsole Output = new();
        using CancelKeyHandler Handler = new(Output);

        bool IsIntercepted = Output.PressCancelKey(ConsoleSpecialKey.ControlBreak);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsIntercepted, Is.False);
        Assert.That(Handler.Token.IsCancellationRequested, Is.False);
    }

    // An event raise calls the handlers subscribed when it starts, so the handler of a disposed CancelKeyHandler can still be called.
    [Test]
    public void TestControlCAfterDispose()
    {
        using TestConsole Output = new();
        CancelKeyHandler? Handler = null;
        Output.CancelKeyPress += (sender, args) => Handler?.Dispose();
        using CancelKeyHandler CreatedHandler = new(Output);
        Handler = CreatedHandler;

        bool IsIntercepted = Output.PressCancelKey(ConsoleSpecialKey.ControlC);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsIntercepted, Is.False);
        Assert.That(Output.HandlerCount, Is.EqualTo(1));
    }

    [Test]
    public void TestHandlerRemovedOnDispose()
    {
        using TestConsole Output = new();
        int CountBeforeDispose = CountHandlersBeforeDispose(Output);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(CountBeforeDispose, Is.EqualTo(1));
        Assert.That(Output.HandlerCount, Is.Zero);
    }

    private static int CountHandlersBeforeDispose(TestConsole output)
    {
        using CancelKeyHandler Handler = new(output);
        return output.HandlerCount;
    }

    private static string[] CreateRealistic(TestFolder folder, out string contract)
    {
        contract = Sample.Wrap(TestDataLoader.LoadText(TestDataLoader.RealisticContract));
        string DocumentationPath = folder.WriteText(DocumentationFileName, TestDataLoader.LoadText(TestDataLoader.RealisticDocumentation));
        string ContractPath = folder.WriteText(ContractFileName, contract);

        return [DocumentationPath, ContractPath];
    }

    private static string ReadHash(TestFolder folder)
    {
        AssemblyContract Contract = Sample.ReadContract(folder.ReadText(ContractFileName));
        return Contract.Hash;
    }
}
