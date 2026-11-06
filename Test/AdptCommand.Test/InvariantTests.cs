namespace CSharpV.Adpt.Command.Test;

using System;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class InvariantTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string Condition = "!Lines.IsDefault";
    private const string Description = "The collection of lines is initialized.";

    private const string Documentation = $"""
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
                    <invariant condition="{Condition}">{Description}</invariant>
                </member>
            </members>
        </doc>
        """;

    [Test]
    public async Task TestInvariantContract()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        TypeContract Type = Contract.Namespaces[0].Types[0];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Type.Invariants, Is.EqualTo([new Invariant(Condition, Description, ConditionSource.Declared)]));
        Assert.That(Type.Methods, Is.Empty);
        Assert.That(Type.Properties, Is.Empty);
    }

    [TestCase("-a")]
    [TestCase("--display-altered-contracts")]
    public async Task TestAlteredTypeDisplayed(string option)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [.. Arguments, option, "--no-stats"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Is.EqualTo([$"{TypeFullName}."]));
    }

    [Test]
    public async Task TestUnchangedTypeNotDisplayed()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole FirstOutput = new();
        int FirstCode = await Program.RunAsync(FirstOutput, [.. Arguments, "-a", "--no-stats"]).ConfigureAwait(false);
        using TestConsole SecondOutput = new();
        int SecondCode = await Program.RunAsync(SecondOutput, [.. Arguments, "-a", "--no-stats"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondOutput.OutLines, Is.Empty);
    }

    private static string[] CreateArguments(TestFolder folder)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, Documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
