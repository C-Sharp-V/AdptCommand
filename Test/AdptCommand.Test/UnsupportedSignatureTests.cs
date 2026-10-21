namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class UnsupportedSignatureTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string ReadSignature = "Read(System.String)";
    private const string FunctionPointerSignature = "Initialize(=FUNC:System.Void(System.Int32))";

    [Test]
    [TestCase(FunctionPointerSignature)]
    [TestCase("As``2(Sample.Text.Buffer{T})")]
    [TestCase("op_Implicit(T[])~Sample.Text.Buffer{`0}")]
    [TestCase("Initialize(delegate* unmanaged{System.Int32*, System.Void})")]
    [TestCase("Initialize()")]
    public async Task TestMethodSkipped(string signature)
    {
        string FullName = $"{TypeFullName}.{signature}";

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(FullName));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> MethodList = Contract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Does.Contain($"Unsupported method signature in '{FullName}', the method is skipped."));
        Assert.That(MethodList, Has.Length.EqualTo(1));
        Assert.That(MethodList[0].Signature, Is.EqualTo(ReadSignature));
        Assert.That(Output.OutLines, Does.Contain("Number of methods: 1."));
    }

    [Test]
    public async Task TestWarningPrintedWithQuietErrors()
    {
        const string FullName = $"{TypeFullName}.{FunctionPointerSignature}";

        using TestFolder Folder = new();
        string[] Arguments = [.. CreateArguments(Folder, CreateDocumentation(FullName)), "--quiet-errors"];

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutLines, Does.Contain($"Unsupported method signature in '{FullName}', the method is skipped."));
    }

    [Test]
    public async Task TestSecondRun()
    {
        const string FullName = $"{TypeFullName}.{FunctionPointerSignature}";

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(FullName));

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
        Assert.That(SecondOutput.OutLines, Does.Contain($"Unsupported method signature in '{FullName}', the method is skipped."));
    }

    private static string CreateDocumentation(string skippedFullName)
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
                    <member name="M:{skippedFullName}">
                        <param name="callback">The callback.</param>
                        <exception cref="T:System.ArgumentNullException"><paramref name="callback"/> is null.</exception>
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
