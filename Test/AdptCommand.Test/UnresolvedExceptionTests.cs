namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class UnresolvedExceptionTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string ReadSignature = "Read(System.String)";

    [Test]
    public async Task TestUnresolvedExceptionIgnored()
    {
        const string Exceptions = """
            <exception cref="!:NoSuchException">The text is invalid.</exception>
            <exception cref="T:System.ArgumentNullException"><paramref name="text"/> is null.</exception>
            """;

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(Exceptions));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> MethodList = Contract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(MethodList, Has.Length.EqualTo(1));
        Assert.That(MethodList[0].Signature, Is.EqualTo(ReadSignature));
        Assert.That(MethodList[0].Contract.Preconditions, Has.Length.EqualTo(1));
    }

    [Test]
    public async Task TestOnlyUnresolvedException()
    {
        const string Exceptions = """<exception cref="!:NoSuchException">The text is invalid.</exception>""";

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(Exceptions));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Contract.Namespaces, Is.Empty);
        Assert.That(Output.OutLines, Does.Contain("Number of methods: 1."));
    }

    [Test]
    [TestCase("M:Sample.Text.FileReader.Close")]
    [TestCase("P:Sample.Text.FileReader.Text")]
    public async Task TestInvalidCref(string cref)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation($"""<exception cref="{cref}">The text is invalid.</exception>"""));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Invalid <exception> cref '{cref}' in '{TypeFullName}.{ReadSignature}'.")));
    }

    private static string CreateDocumentation(string exceptions)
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
                    <member name="M:{TypeFullName}.{ReadSignature}">
                        <param name="text">The text.</param>
                        {exceptions}
                    </member>
                </members>
            </doc>
            """;

    private static string[] CreateArguments(TestFolder folder, string documentation)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
