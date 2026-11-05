namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class NonMethodInheritDocTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string ReadSignature = "Read(System.String)";
    private const string FormatSignature = "Format(System.String)";

    [Test]
    [TestCase($"P:{TypeFullName}.Text")]
    [TestCase($"T:{TypeFullName}")]
    [TestCase($"F:{TypeFullName}.Buffer")]
    [TestCase($"E:{TypeFullName}.Changed")]
    public async Task TestMethodSkipped(string cref)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(CreateInheritedMember(cref)));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> MethodList = Contract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(MethodList, Has.Length.EqualTo(1));
        Assert.That(MethodList[0].Signature, Is.EqualTo(ReadSignature));
        Assert.That(Output.OutLines, Does.Contain("Number of methods: 1."));
    }

    [Test]
    public async Task TestExistingContractKept()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(CreateDocumentedMember()));

        using TestConsole FirstOutput = new();
        int FirstCode = await Program.RunAsync(FirstOutput, Arguments).ConfigureAwait(false);
        AssemblyContract FirstContract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> FirstMethodList = FirstContract.Namespaces[0].Types[0].Methods;

        _ = Folder.WriteText(Sample.DocumentationFileName, CreateDocumentation(CreateInheritedMember($"P:{TypeFullName}.Text")));

        using TestConsole SecondOutput = new();
        int SecondCode = await Program.RunAsync(SecondOutput, Arguments).ConfigureAwait(false);
        AssemblyContract SecondContract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> SecondMethodList = SecondContract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondOutput.ErrorText, Is.Empty);
        Assert.That(FirstMethodList, Has.Length.EqualTo(2));
        Assert.That(FirstMethodList[1].Signature, Is.EqualTo(FormatSignature));
        Assert.That(FirstMethodList[1].Contract.Preconditions, Has.Length.EqualTo(1));
        Assert.That(SecondMethodList, Is.EqualTo(FirstMethodList));
        Assert.That(SecondOutput.OutLines, Does.Contain("Number of methods: 1."));
    }

    [Test]
    [TestCase("N:Sample.Text")]
    [TestCase("!:Text")]
    public async Task TestInvalidCref(string cref)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(CreateInheritedMember(cref)));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Invalid <inheritdoc> cref '{cref}' in '{TypeFullName}.{FormatSignature}'.")));
    }

    private static string CreateInheritedMember(string cref)
        => $"""
            <member name="M:{TypeFullName}.{FormatSignature}">
                <inheritdoc cref="{cref}"/>
            </member>
            """;

    private static string CreateDocumentedMember()
        => $"""
            <member name="M:{TypeFullName}.{FormatSignature}">
                <param name="text">The text.</param>
                <exception cref="T:System.ArgumentNullException"><paramref name="text"/> is null.</exception>
            </member>
            """;

    private static string CreateDocumentation(string formatMember)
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
                        <exception cref="T:System.ArgumentNullException"><paramref name="text"/> is null.</exception>
                    </member>
                    {formatMember}
                </members>
            </doc>
            """;

    private static string[] CreateArguments(TestFolder folder, string documentation)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
