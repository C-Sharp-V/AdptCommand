namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class InheritDocTests
{
    private const string MethodSignature = "Read(System.Int32)";
    private const string Documentation = $"""
        <?xml version="1.0"?>
        <doc>
            <assembly>
                <name>{Sample.AssemblyName}</name>
            </assembly>
            <members>
                <member name="T:Sample.Text.FileReader">
                    <summary>
                    A file reader.
                    </summary>
                </member>
                <member name="M:Sample.Text.FileReader.{MethodSignature}">
                    <inheritdoc/>
                </member>
            </members>
        </doc>
        """;

    [Test]
    public async Task TestEmptyInheritDoc()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> MethodList = Contract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(MethodList, Has.Length.EqualTo(1));
        Assert.That(MethodList[0].Signature, Is.EqualTo(MethodSignature));
        Assert.That(MethodList[0].InheritDoc, Is.EqualTo(FullMethodName.Empty));
    }

    [Test]
    public async Task TestEmptyInheritDocSecondRun()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder);

        using TestConsole FirstOutput = new();
        int FirstCode = await Program.RunAsync(FirstOutput, Arguments).ConfigureAwait(false);
        string FirstContent = Folder.ReadText(Sample.ContractFileName);

        using TestConsole SecondOutput = new();
        int SecondCode = await Program.RunAsync(SecondOutput, Arguments).ConfigureAwait(false);
        string SecondContent = Folder.ReadText(Sample.ContractFileName);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondContent, Is.EqualTo(FirstContent));
        Assert.That(SecondOutput.ErrorText, Is.Empty);
    }

    private static string[] CreateArguments(TestFolder folder)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, Documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
