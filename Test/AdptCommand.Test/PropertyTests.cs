namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class PropertyTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string IndexerSignature = "Item(System.String)";
    private const string CountSignature = "Count";
    private const string KeyCondition = "key is not null";
    private const string CountCondition = "value >= 0";

    private const string IndexerMember = $"""
        <member name="P:{TypeFullName}.{IndexerSignature}">
            <param name="key">The key.</param>
            <exception cref="T:System.ArgumentNullException"><paramref name="key"/> is null.</exception>
        </member>
        """;

    private const string CountMember = $"""
        <member name="P:{TypeFullName}.{CountSignature}">
            <precondition condition="{CountCondition}" cref="T:System.ArgumentOutOfRangeException" accessor="set">The count must not be negative.</precondition>
            <nothrow accessor="set"/>
        </member>
        """;

    [Test]
    public async Task TestIndexerContract()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(IndexerMember));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        TypeContract Type = Contract.Namespaces[0].Types[0];
        ImmutableArray<PropertyContract> PropertyList = Type.Properties;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Type.Methods, Is.Empty);
        Assert.That(PropertyList, Has.Length.EqualTo(1));
        Assert.That(PropertyList[0].Signature, Is.EqualTo(IndexerSignature));
        Assert.That(PropertyList[0].GetterContract?.Preconditions.Select(p => p.Condition), Is.EqualTo([KeyCondition]));
        Assert.That(PropertyList[0].SetterContract?.Preconditions.Select(p => p.Condition), Is.EqualTo([KeyCondition]));
        Assert.That(Output.OutLines, Does.Contain("Number of properties: 1."));
    }

    [Test]
    public async Task TestAccessorContract()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(CountMember));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<PropertyContract> PropertyList = Contract.Namespaces[0].Types[0].Properties;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(PropertyList, Has.Length.EqualTo(1));
        Assert.That(PropertyList[0].Signature, Is.EqualTo(CountSignature));
        Assert.That(PropertyList[0].GetterContract, Is.Null);
        Assert.That(PropertyList[0].SetterContract?.Preconditions.Select(p => p.Condition), Is.EqualTo([CountCondition]));
        Assert.That(PropertyList[0].SetterContract?.ThrowBehavior, Is.EqualTo(ThrowBehavior.NoThrow));
    }

    [TestCase("-a")]
    [TestCase("--display-altered-contracts")]
    public async Task TestAlteredPropertiesDisplayed(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation($"{IndexerMember}{CountMember}"));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, option, "--no-stats"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines.Take(2), Is.EqualTo([$"{TypeFullName}.{IndexerSignature}.", $"{TypeFullName}.{CountSignature}."]));
    }

    [Test]
    public async Task TestUnchangedPropertiesNotDisplayed()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation($"{IndexerMember}{CountMember}"));

        using TestConsole FirstOutput = new();
        int FirstCode = await Program.RunAsync(FirstOutput, [.. Arguments, "-a", "--no-stats"]).ConfigureAwait(false);
        using TestConsole SecondOutput = new();
        int SecondCode = await Program.RunAsync(SecondOutput, [.. Arguments, "-a", "--no-stats"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondOutput.OutLines, Does.Not.Contain($"{TypeFullName}.{IndexerSignature}."));
        Assert.That(SecondOutput.OutLines, Does.Not.Contain($"{TypeFullName}.{CountSignature}."));
    }

    private static string CreateDocumentation(string members)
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
                    {members}
                </members>
            </doc>
            """;

    private static string[] CreateArguments(TestFolder folder, string documentation)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
