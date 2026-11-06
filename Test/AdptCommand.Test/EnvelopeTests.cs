namespace CSharpV.Adpt.Command.Test;

using System;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;

[TestFixture]
internal sealed class EnvelopeTests
{
    private const string FormatVersionProperty = $"\"FormatVersion\":\"{Sample.FormatVersion}\"";
    private const string ContractProperty = $"\"Contract\":{Sample.EmptyContract}";
    private const string NotJson = "This is not JSON.";
    private const string Truncated = $"{{{FormatVersionProperty},";
    private const string NotAnObject = $"[{Sample.EmptyContract}]";
    private const string StringValue = $"\"{Sample.FormatVersion}\"";
    private const string MissingFormatVersion = $"{{{ContractProperty}}}";
    private const string MissingContract = $"{{{FormatVersionProperty}}}";
    private const string FormatVersionNumber = $$"""{"FormatVersion":1,{{ContractProperty}}}""";
    private const string FormatVersionNull = $$"""{"FormatVersion":null,{{ContractProperty}}}""";
    private const string ContractString = $$"""{{{FormatVersionProperty}},"Contract":"Text"}""";
    private const string ContractArray = $$"""{{{FormatVersionProperty}},"Contract":[]}""";
    private const string ContractNull = $$"""{{{FormatVersionProperty}},"Contract":null}""";
    private const string ExtraProperty = $$"""{{{FormatVersionProperty}},{{ContractProperty}},"Extra":0}""";
    private const string WrongCase = $$"""{"formatVersion":"{{Sample.FormatVersion}}",{{ContractProperty}}}""";
    private const string DuplicateFormatVersion = $$"""{{{FormatVersionProperty}},{{FormatVersionProperty}},{{ContractProperty}}}""";
    private const string DuplicateContract = $$"""{{{FormatVersionProperty}},{{ContractProperty}},{{ContractProperty}}}""";
    private const string TrailingComma = $$"""{{{FormatVersionProperty}},{{ContractProperty}},}""";
    private const string Comment = $$"""{/* Comment */{{FormatVersionProperty}},{{ContractProperty}}}""";
    private const string TrailingContent = $$"""{{{FormatVersionProperty}},{{ContractProperty}}}{}""";
    private const string ReversedOrder = $$"""{{{ContractProperty}},{{FormatVersionProperty}}}""";
    private const string Indented = $$"""
        {
            {{FormatVersionProperty}},
            {{ContractProperty}}
        }
        """;

    [TestCase(NotJson)]
    [TestCase(Truncated)]
    [TestCase(NotAnObject)]
    [TestCase(StringValue)]
    [TestCase(MissingFormatVersion)]
    [TestCase(MissingContract)]
    [TestCase(FormatVersionNumber)]
    [TestCase(FormatVersionNull)]
    [TestCase(ContractString)]
    [TestCase(ContractArray)]
    [TestCase(ContractNull)]
    [TestCase(ExtraProperty)]
    [TestCase(WrongCase)]
    [TestCase(DuplicateFormatVersion)]
    [TestCase(DuplicateContract)]
    [TestCase(TrailingComma)]
    [TestCase(Comment)]
    [TestCase(TrailingContent)]
    public async Task TestInvalidEnvelope(string envelope)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, envelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidContractFormat));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"File '{ContractPath}' is not a valid code contract file.")));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(envelope));
    }

    [TestCase(NotAnObject)]
    [TestCase(StringValue)]
    [TestCase(MissingFormatVersion)]
    [TestCase(MissingContract)]
    [TestCase(FormatVersionNumber)]
    [TestCase(FormatVersionNull)]
    [TestCase(ContractString)]
    [TestCase(ContractArray)]
    [TestCase(ContractNull)]
    [TestCase(ExtraProperty)]
    [TestCase(WrongCase)]
    [TestCase(DuplicateFormatVersion)]
    [TestCase(DuplicateContract)]
    [TestCase(ReversedOrder)]
    [TestCase(Indented)]
    public void TestCaseIsValidJson(string envelope)
    {
        using JsonDocument Document = JsonDocument.Parse(envelope);

        Assert.That(Document.RootElement.ValueKind, Is.Not.EqualTo(JsonValueKind.Undefined));
    }

    [Test]
    public async Task TestEmptyFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteBytes(Sample.ContractFileName, []);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidContractFormat));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"File '{ContractPath}' is not a valid code contract file.")));
    }

    [Test]
    public async Task TestInvalidEnvelopeQuiet()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, NotJson);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "-q"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidContractFormat));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [TestCase("1.0")]
    [TestCase("2.0.0")]
    [TestCase("2")]
    [TestCase("2.0 ")]
    [TestCase(" 2.0")]
    [TestCase("v2.0")]
    [TestCase("2.1.0")]
    [TestCase("2.1 ")]
    [TestCase("2.2")]
    [TestCase("3.0")]
    public async Task TestUnsupportedFormatVersion(string version)
    {
        string Envelope = $$"""{"FormatVersion":"{{version}}",{{ContractProperty}}}""";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Envelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidContractFormat));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"File '{ContractPath}' has unsupported format version '{version}'.")));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Envelope));
    }

    [Test]
    public async Task TestUnsupportedFormatVersionQuiet()
    {
        const string Envelope = $$"""{"FormatVersion":"1.0",{{ContractProperty}}}""";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Envelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath, "-q"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.InvalidContractFormat));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [TestCase(Sample.ValidEnvelope)]
    [TestCase(ReversedOrder)]
    [TestCase(Indented)]
    public async Task TestValidEnvelope(string envelope)
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, envelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Is.EqualTo(Sample.EmptyStats));
    }

    [Test]
    public async Task TestPreviousFormatVersionAccepted()
    {
        const string Envelope = $$"""{"FormatVersion":"{{Sample.PreviousFormatVersion}}",{{ContractProperty}}}""";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Envelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Is.EqualTo(Sample.EmptyStats));
        Assert.That(Sample.ReadFormatVersion(Folder.ReadText(Sample.ContractFileName)), Is.EqualTo(Sample.FormatVersion));
    }

    [Test]
    public async Task TestByteOrderMarkAccepted()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Sample.ValidDocumentation);
        string ContractPath = Folder.WriteBytes(Sample.ContractFileName, [0xEF, 0xBB, 0xBF, .. Sample.Utf8NoBom.GetBytes(Sample.ValidEnvelope)]);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Folder.ReadBytes(Sample.ContractFileName)[0], Is.EqualTo((byte)'{'));
    }
}
