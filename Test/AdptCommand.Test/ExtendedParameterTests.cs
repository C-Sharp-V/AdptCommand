namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class ExtendedParameterTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string ReadSignature = "Read(System.Byte*,System.Int32[],System.String[0:,0:]@)";
    private const string WriteSignature = "Write(System.Int32@)";
    private const string InheritedNamespace = "Sample.Text";
    private const string InheritedTypeName = "IWriter";
    private const string InheritedSignature = "Write(System.Int32*[]@)";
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
                </member>
                <member name="M:{TypeFullName}.{ReadSignature}">
                    <param name="text">The text.</param>
                    <exception cref="T:System.ArgumentNullException"><paramref name="text"/> is null.</exception>
                </member>
                <member name="M:{TypeFullName}.{WriteSignature}">
                    <inheritdoc cref="M:{InheritedNamespace}.{InheritedTypeName}.{InheritedSignature}"/>
                </member>
            </members>
        </doc>
        """;

    [Test]
    public void TestExtendedParameters()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, Documentation);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Arguments);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> MethodList = Contract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(MethodList, Has.Length.EqualTo(2));
        Assert.That(MethodList[0].Signature, Is.EqualTo(ReadSignature));
        Assert.That(MethodList[0].Preconditions, Has.Length.EqualTo(1));
        Assert.That(MethodList[1].Signature, Is.EqualTo(WriteSignature));
        Assert.That(MethodList[1].InheritDoc, Is.EqualTo(new FullMethodName(InheritedNamespace, InheritedTypeName, InheritedSignature)));
    }

    [Test]
    public void TestExtendedParametersSecondRun()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, Documentation);

        using TestConsole FirstOutput = new();
        int FirstCode = Program.Run(FirstOutput, Arguments);
        string FirstContent = Folder.ReadText(Sample.ContractFileName);

        using TestConsole SecondOutput = new();
        int SecondCode = Program.Run(SecondOutput, Arguments);
        string SecondContent = Folder.ReadText(Sample.ContractFileName);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(SecondContent, Is.EqualTo(FirstContent));
        Assert.That(SecondOutput.ErrorText, Is.Empty);
    }

    [Test]
    public void TestUnsupportedParameter()
    {
        const string FullName = $"{TypeFullName}.Read(=FUNC:System.Void(System.Int32))";
        const string UnsupportedDocumentation = $"""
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
                    <member name="M:{FullName}">
                        <inheritdoc/>
                    </member>
                </members>
            </doc>
            """;

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, UnsupportedDocumentation);

        using TestConsole Output = new();
        int Code = Program.Run(Output, Arguments);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines($"Unsupported method signature in '{FullName}'.")));
    }

    private static string[] CreateArguments(TestFolder folder, string documentation)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
