namespace CSharpV.Adpt.Command.Test;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class ExplicitImplementationNameTests
{
    private const string TypeFullName = "Sample.Text.FileReader";
    private const string AtSignSignature = "System#Collections#Generic#ICollection{System#Collections#Generic#KeyValuePair{TKey@TValue}}#Add(System.String)";
    private const string AtSignCompilerSignature = "System#Collections#Generic#ICollection{System#Collections#Generic#KeyValuePair{TKey,TValue}}#Add(System.String)";

    [Test]
    [TestCase(AtSignSignature, AtSignCompilerSignature)]
    [TestCase("System#Collections#Generic#IEnumerable<System#String>#GetEnumerator(System.String)",
              "System#Collections#Generic#IEnumerable{System#String}#GetEnumerator(System.String)")]
    [TestCase("Ns#IFoo<Ns#IPair<System#String@System#Int32>>#Bar(System.String@)",
              "Ns#IFoo{Ns#IPair{System#String,System#Int32}}#Bar(System.String@)")]
    [TestCase("System#Numerics#IBinaryInteger<nint>#Bar(System.String)",
              "System#Numerics#IBinaryInteger{nint}#Bar(System.String)")]
    public async Task TestMethodNameNormalized(string writtenSignature, string compilerSignature)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(MethodMember(writtenSignature)));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> MethodList = Contract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(Output.OutText, Does.Not.Contain("Unsupported method signature"));
        Assert.That(MethodList, Has.Length.EqualTo(1));
        Assert.That(MethodList[0].Signature, Is.EqualTo(compilerSignature));
        Assert.That(Output.OutLines, Does.Contain("Number of methods: 1."));
    }

    [Test]
    public async Task TestSameContractAsCompilerForm()
    {
        using TestFolder WrittenFolder = new();
        string[] WrittenArguments = CreateArguments(WrittenFolder, CreateDocumentation(MethodMember(AtSignSignature)));
        using TestFolder CompilerFolder = new();
        string[] CompilerArguments = CreateArguments(CompilerFolder, CreateDocumentation(MethodMember(AtSignCompilerSignature)));

        using TestConsole WrittenOutput = new();
        int WrittenCode = await Program.RunAsync(WrittenOutput, WrittenArguments).ConfigureAwait(false);
        using TestConsole CompilerOutput = new();
        int CompilerCode = await Program.RunAsync(CompilerOutput, CompilerArguments).ConfigureAwait(false);

        // The hash differs since it is computed from the documentation file.
        AssemblyContract WrittenContract = Sample.ReadContract(WrittenFolder.ReadText(Sample.ContractFileName));
        AssemblyContract CompilerContract = Sample.ReadContract(CompilerFolder.ReadText(Sample.ContractFileName));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(WrittenCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(CompilerCode, Is.EqualTo((int)ExitCode.Success));
        Assert.That(WrittenContract.Namespaces, Is.Not.Empty);
        Assert.That(WrittenContract.Namespaces, Is.EqualTo(CompilerContract.Namespaces));
    }

    [Test]
    public async Task TestInheritDocCrefNormalized()
    {
        const string MethodSignature = "Read(System.Int32)";
        const string WrittenSignature = "Ns#IFoo<System#String@System#Int32>#Bar(System.String)";
        const string CompilerSignature = "Ns#IFoo{System#String,System#Int32}#Bar(System.String)";

        string Member = $"""
            <member name="M:{TypeFullName}.{MethodSignature}">
                <inheritdoc cref="{Escape($"M:Ns.Base.{WrittenSignature}")}"/>
            </member>
            """;

        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(Member));

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        AssemblyContract Contract = Sample.ReadContract(Folder.ReadText(Sample.ContractFileName));
        ImmutableArray<MethodContract> MethodList = Contract.Namespaces[0].Types[0].Methods;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Output.ErrorText, Is.Empty);
        Assert.That(MethodList, Has.Length.EqualTo(1));
        Assert.That(MethodList[0].Signature, Is.EqualTo(MethodSignature));
        Assert.That(MethodList[0].InheritDoc, Is.EqualTo(new FullMemberName("Ns", "Base", CompilerSignature)));
    }

    [Test]
    public async Task TestSecondRun()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateArguments(Folder, CreateDocumentation(MethodMember(AtSignSignature)));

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

    private static string MethodMember(string signature)
        => $"""
            <member name="M:{Escape($"{TypeFullName}.{signature}")}">
                <param name="text">The text.</param>
                <exception cref="T:System.ArgumentNullException"><paramref name="text"/> is null.</exception>
            </member>
            """;

    private static string CreateDocumentation(string member)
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
                    {member}
                </members>
            </doc>
            """;

    private static string Escape(string name)
        => name.Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);

    private static string[] CreateArguments(TestFolder folder, string documentation)
    {
        string DocumentationPath = folder.WriteText(Sample.DocumentationFileName, documentation);

        return [DocumentationPath, folder.GetPath(Sample.ContractFileName)];
    }
}
