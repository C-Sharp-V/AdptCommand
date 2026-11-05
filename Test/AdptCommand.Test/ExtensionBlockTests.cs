namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class ExtensionBlockTests
{
    private const string DocumentationFileName = "Sample.Extensions.xml";
    private const string ContractFileName = "Sample.Extensions.json";
    private const string TypeFullName = "Sample.Extensions.TextExtensions";

    private static readonly string[] AlteredMethods =
    [
        $"{TypeFullName}.Pad(System.String).",
        $"{TypeFullName}.Repeat(System.String,System.Int32).",
        $"{TypeFullName}.Make(System.String).",
        $"{TypeFullName}.CopyTo(System.String,System.Char[],System.Int32).",
        $"{TypeFullName}.Padded(System.String).",
        $"{TypeFullName}.AddMany``2(System.Collections.Generic.List{{``0}},``1,System.Int32@).",
        $"{TypeFullName}.ParseText(System.String).",
    ];

    private static readonly string[] Patterns =
    [
        """Pattern '<paramref name="|P1|"/> is null.' found 5 time(s).""",
        """Pattern '<paramref name="|R|"/> is null.' found 2 time(s).""",
        """Pattern '<paramref name="|P1|"/> is negative, or is greater than the length of <paramref name="|P2|"/>.' found 1 time(s).""",
        """Pattern '<paramref name="|P1|"/> is negative or zero.' found 1 time(s).""",
    ];

    private static readonly string[] Stats =
    [
        "Number of methods: 7.",
        "Number of properties: 0.",
        "Number of patterns converted: 9.",
        "Number of patterns not converted: 0.",
        "Number of methods for which at least one pattern was converted: 6.",
        "Number of methods for which all patterns were converted: 6.",
    ];

    [Test]
    public async Task TestExtensionBlocksOutput()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateExtensions(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, "-a"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo(AlteredMethods.Concat(Patterns).Concat(Stats)));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestExtensionBlocksContract()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateExtensions(Folder);
        AssemblyContract Expected = Sample.ReadContract(Sample.Wrap(TestDataLoader.LoadText(TestDataLoader.ExtensionsExpected)));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(ContractFileName));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Contract.Name, Is.EqualTo(Expected.Name));
        Assert.That(Contract.Namespaces, Is.EqualTo(Expected.Namespaces));
    }

    [TestCase("Repeat(System.String,System.Int32)", new string[] { "s is not null", "count > 0" }, Description = "Instance member, with the receiver in a precondition")]
    [TestCase("Make(System.String)", new string[] { "value is not null" }, Description = "Static member")]
    [TestCase("CopyTo(System.String,System.Char[],System.Int32)", new string[] { "buffer is not null", "offset >= 0 && offset <= buffer.Length" }, Description = "Second block with the same receiver type")]
    [TestCase("AddMany``2(System.Collections.Generic.List{``0},``1,System.Int32@)", new string[] { "list is not null", "item is not null" }, Description = "Generic block and generic member")]
    [TestCase("ParseText(System.String)", new string[] { "text is not null" }, Description = "Block with an unnamed receiver")]
    public async Task TestExtensionMember(string signature, string[] conditions)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateExtensions(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        ImmutableArray<MethodContract> MethodList = ReadMethods(Folder);
        MethodContract? Method = MethodList.FirstOrDefault(p => p.Signature == signature);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Condition), Is.EqualTo(conditions));
    }

    [Test]
    public async Task TestExtensionMemberInheritDoc()
    {
        const string Namespace = "Sample.Extensions";
        const string TypeName = "TextExtensions";
        const string InheritedSignature = "Pad(System.String)";

        using TestFolder Folder = new();
        string[] Arguments = CreateExtensions(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        ImmutableArray<MethodContract> MethodList = ReadMethods(Folder);
        MethodContract? Method = MethodList.FirstOrDefault(p => p.Signature == "Padded(System.String)");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method?.InheritDoc, Is.EqualTo(new FullMemberName(Namespace, TypeName, InheritedSignature)));
    }

    [Test]
    public async Task TestExtensionPropertyIgnored()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateExtensions(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        ImmutableArray<MethodContract> MethodList = ReadMethods(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(MethodList.Select(p => p.Signature), Has.None.StartsWith("get_Len"));
        Assert.That(MethodList.Select(p => p.Signature), Has.None.Contains("<G>$"));
    }

    [Test]
    public async Task TestExtensionBlocksSecondRun()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateExtensions(Folder);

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

    private static string[] CreateExtensions(TestFolder folder)
    {
        string DocumentationPath = folder.WriteText(DocumentationFileName, TestDataLoader.LoadText(TestDataLoader.ExtensionsDocumentation));

        return [DocumentationPath, folder.GetPath(ContractFileName)];
    }

    private static ImmutableArray<MethodContract> ReadMethods(TestFolder folder)
    {
        AssemblyContract Contract = Sample.ReadContract(folder.ReadText(ContractFileName));

        return Contract.Namespaces.Length > 0 && Contract.Namespaces[0].Types.Length > 0
            ? Contract.Namespaces[0].Types[0].Methods
            : [];
    }
}
