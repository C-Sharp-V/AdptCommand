namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class NoThrowTests
{
    private const string NamespaceName = "Sample.Text";
    private const string TypeFullName = $"{NamespaceName}.FileReader";
    private const string ReadSignature = "Read(System.String)";
    private const string MethodFullName = $"{TypeFullName}.{ReadSignature}";
    private const string NoThrowTag = "<nothrow/>";
    private const string NullException = """<exception cref="T:System.ArgumentNullException"><paramref name="text"/> is null.</exception>""";
    private const string ThrowingException = """<exception cref="T:System.InvalidOperationException">The reader is closed.</exception>""";

    [TestCase(NoThrowTag)]
    [TestCase("<nothrow></nothrow>")]
    [TestCase("<nothrow>   </nothrow>")]
    public async Task TestNoThrowCreatesContract(string noThrow)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(noThrow));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.Signature, Is.EqualTo(ReadSignature));
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.NoThrow));
        Assert.That(Method.Contract.Preconditions, Is.Empty);
        Assert.That(Method.Contract.Postconditions, Is.Empty);
        Assert.That(Method.Contract.Exceptions, Is.Empty);
    }

    [Test]
    public async Task TestNoThrowWithPrecondition()
    {
        const string Precondition = """<precondition cref="T:System.ArgumentNullException" condition="text is not null">The text is required.</precondition>""";

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation($"{Precondition}{NoThrowTag}"));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.NoThrow));
        Assert.That(Method.Contract.Preconditions, Has.Length.EqualTo(1));
        Assert.That(Method.Contract.Preconditions[0].Condition, Is.EqualTo("text is not null"));
        Assert.That(Method.Contract.Preconditions[0].Source, Is.EqualTo(ConditionSource.Declared));
    }

    [TestCase("-a")]
    [TestCase("--display-altered-contracts")]
    public async Task TestNoThrowDisplayedAsAltered(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(NoThrowTag));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, option, "-n"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.OutLines, Is.EqualTo([$"{MethodFullName}."]));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestNoThrowSetOnExistingContract()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(NoThrowTag));
        _ = Folder.WriteText(Sample.ContractFileName, CreateContract(exceptions: [], throwBehavior: ThrowBehavior.Unspecified));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.NoThrow));
    }

    [TestCase("<returns>The text read.</returns>")]
    [TestCase(NullException)]
    public async Task TestNoThrowKeptWithoutTag(string exceptions)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(exceptions));
        _ = Folder.WriteText(Sample.ContractFileName, CreateContract(exceptions: [], throwBehavior: ThrowBehavior.NoThrow));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.NoThrow));
    }

    [TestCase(ThrowingException)]
    [TestCase("""<exception cref="!:NoSuchException">The text is invalid.</exception>""")]
    public async Task TestNoThrowClearedByThrowingException(string exceptions)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(exceptions));
        _ = Folder.WriteText(Sample.ContractFileName, CreateContract(exceptions: [], throwBehavior: ThrowBehavior.NoThrow));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.MayThrow));
    }

    [Test]
    public async Task TestNoThrowKeptByInheritDoc()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateInheritDocDocumentation(string.Empty));
        _ = Folder.WriteText(Sample.ContractFileName, CreateContract(exceptions: [], throwBehavior: ThrowBehavior.NoThrow));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.InheritDoc, Is.EqualTo(FullMemberName.Empty));
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.NoThrow));
    }

    [TestCase("""<nothrow kind="all"/>""")]
    [TestCase("""<nothrow><see langword="null"/></nothrow>""")]
    [TestCase("<nothrow>Never.</nothrow>")]
    public async Task TestInvalidNoThrow(string noThrow)
    {
        const string Error = $"Invalid <nothrow> element in '{MethodFullName}'.";

        await AssertConversionErrorAsync(CreateDocumentation(noThrow), Error).ConfigureAwait(false);
    }

    [Test]
    public async Task TestMoreThanOneNoThrow()
    {
        const string Error = $"More than one <nothrow> element in '{MethodFullName}'.";

        await AssertConversionErrorAsync(CreateDocumentation($"{NoThrowTag}{NoThrowTag}"), Error).ConfigureAwait(false);
    }

    [TestCase(NullException)]
    [TestCase(ThrowingException)]
    [TestCase("""<exception cref="!:NoSuchException">The text is invalid.</exception>""")]
    public async Task TestNoThrowMixedWithException(string exceptions)
    {
        const string Error = $"<nothrow> mixed with <exception> elements in '{MethodFullName}'.";

        await AssertConversionErrorAsync(CreateDocumentation($"{exceptions}{NoThrowTag}"), Error).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNoThrowMixedWithInheritDoc()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateInheritDocDocumentation(NoThrowTag));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.InheritDoc, Is.EqualTo(FullMemberName.Empty));
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.NoThrow));
        Assert.That(Method.Contract.Exceptions, Is.Empty);
    }

    [Test]
    public async Task TestThrowingExceptionMixedWithInheritDoc()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateInheritDocDocumentation(ThrowingException));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract Method = ReadMethod(Folder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Method.InheritDoc, Is.EqualTo(FullMemberName.Empty));
        Assert.That(Method.Contract.ThrowBehavior, Is.EqualTo(ThrowBehavior.MayThrow));
    }

    [Test]
    public async Task TestNoThrowMixedWithNonMethodInheritDoc()
    {
        const string Cref = $"T:{TypeFullName}";
        const string Error = $"<inheritdoc> cref '{Cref}' mixed with <param>, <exception>, <precondition>, <postcondition> or <nothrow> elements in '{MethodFullName}'.";

        await AssertConversionErrorAsync(CreateMemberDocumentation($"""<inheritdoc cref="{Cref}"/>{NoThrowTag}"""), Error).ConfigureAwait(false);
    }

    [Test]
    public async Task TestNoThrowContradictsContractExceptions()
    {
        const string Error = $"<nothrow> element in '{MethodFullName}' contradicts the exceptions of its method contract.";

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(NoThrowTag));
        string Contract = CreateContract(exceptions: [new FullTypeName("System", "InvalidOperationException")], throwBehavior: ThrowBehavior.Unspecified);
        _ = Folder.WriteText(Sample.ContractFileName, Contract);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines(Error)));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Contract));
    }

    private static async Task AssertConversionErrorAsync(string documentation, string error)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, documentation);
        _ = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines(error)));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
    }

    private static string CreateDocumentation(string content)
        => CreateMemberDocumentation($"""
            <param name="text">The text.</param>
                        {content}
            """);

    private static string CreateInheritDocDocumentation(string content)
        => CreateMemberDocumentation($"<inheritdoc/>{content}");

    private static string CreateMemberDocumentation(string content)
        => $"""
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
                    <member name="M:{MethodFullName}">
                        {content}
                    </member>
                </members>
            </doc>
            """;

    private static string CreateContract(ImmutableArray<FullTypeName> exceptions, ThrowBehavior throwBehavior)
    {
        MethodContract Method = new(ReadSignature, InheritDoc: null, new MemberContract(Preconditions: [], Postconditions: [], exceptions, throwBehavior));
        AssemblyContract Contract = new(Hash: string.Empty,
                                        Sample.AssemblyName,
                                        Version: string.Empty,
                                        [new NamespaceContract(NamespaceName, [new TypeContract(TypeFullName, Invariants: [], [Method], Properties: [])])]);

        return Sample.Wrap(Sample.SerializeContract(Contract));
    }

    private static string[] CreateArguments(TestFolder folder, string documentation)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }

    private static MethodContract ReadMethod(TestFolder folder)
    {
        AssemblyContract Contract = Sample.ReadContract(folder.ReadText(Sample.ContractFileName));

        return Contract.Namespaces[0].Types[0].Methods[0];
    }
}
