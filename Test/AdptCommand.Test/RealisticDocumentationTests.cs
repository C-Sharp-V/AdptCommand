namespace CSharpV.Adpt.Command.Test;

using System;
using System.Linq;
using System.Threading.Tasks;
using CSharpV.Models;
using NUnit.Framework;

[TestFixture]
internal sealed class RealisticDocumentationTests
{
    private const string DocumentationFileName = "Sample.Text.xml";
    private const string ContractFileName = "Sample.Text.json";
    private const string TextBufferType = "Sample.Text.TextBuffer";
    private const string CacheType = "Sample.Text.Cache`1";
    private const string EntryType = "Sample.Text.Cache`1.Entry`1";

    [TestCase(TextBufferType, "op_Implicit(Sample.Text.TextBuffer)~System.String", new string[] { "buffer is not null" }, Description = "Conversion operator")]
    [TestCase(TextBufferType, "System#IComparable{Sample#Text#TextBuffer}#CompareTo(Sample.Text.TextBuffer)", new string[] { "other is not null" }, Description = "Explicit interface implementation")]
    [TestCase(EntryType, "Set(`0,`1)", new string[] { "key is not null" }, Description = "Member of a nested generic type")]
    [TestCase(CacheType, "Remove(Sample.Text.Cache{`0}.Entry{System.String})", new string[] { "entry is not null" }, Description = "Nested generic type in a parameter")]
    public async Task TestRealisticMember(string typeSignature, string signature, string[] conditions)
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract? Method = FindMethod(Folder, typeSignature, signature);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Condition), Is.EqualTo(conditions));
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestExplicitImplementationInheritDoc()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract? Method = FindMethod(Folder, TextBufferType, "System#IDisposable#Dispose");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method?.InheritDoc, Is.EqualTo(FullMemberName.Empty));
    }

    [Test]
    public async Task TestStaticConstructorAccepted()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract? Method = FindMethod(Folder, TextBufferType, "#cctor");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method, Is.Null);
        Assert.That(Output.ErrorText, Is.Empty);
    }

    [Test]
    public async Task TestDeclaredConditions()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract? Method = FindMethod(Folder, TextBufferType, "Insert(System.Int32,System.String)");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Condition), Is.EqualTo(["value is not null", "position >= 0 && position <= Text.Length"]));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Source), Is.EqualTo([ConditionSource.Inferred, ConditionSource.Declared]));
        Assert.That(Method?.Contract.Postconditions.Select(p => p.Condition), Is.EqualTo(["Text is not null", "Text.Length == Old(Text.Length) + value.Length"]));
        Assert.That(Method?.Contract.Postconditions.Select(p => p.Source), Is.EqualTo([ConditionSource.Manual, ConditionSource.Declared]));
    }

    [Test]
    public async Task TestGeneratedConditionReplaced()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract? Method = FindMethod(Folder, TextBufferType, "SetClass(System.String)");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Description), Is.EqualTo(["""<paramref name="class" /> is <see langword="null" />."""]));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Source), Is.EqualTo([ConditionSource.Inferred]));
    }

    [Test]
    public async Task TestConditionWithoutSourceReplaced()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        MethodContract? Method = FindMethod(Folder, TextBufferType, "#ctor(System.String)");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Condition), Is.EqualTo(["text is not null"]));
        Assert.That(Method?.Contract.Preconditions.Select(p => p.Source), Is.EqualTo([ConditionSource.Inferred]));
    }

    [Test]
    public async Task TestSourceWrittenAsString()
    {
        using TestFolder Folder = new();
        string[] Arguments = CreateRealistic(Folder);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, Arguments).ConfigureAwait(false);
        string Text = Folder.ReadText(ContractFileName);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Text, Does.Contain("\"Source\":\"Declared\""));
        Assert.That(Text, Does.Contain("\"Source\":\"Inferred\""));
        Assert.That(Text, Does.Contain("\"Source\":\"Manual\""));
    }

    [Test]
    public async Task TestInvalidPrecondition()
    {
        const string Documentation = $"""<?xml version="1.0"?><doc><assembly><name>{Sample.AssemblyName}</name></assembly><members><member name="T:Ns.Holder"><summary>A holder.</summary></member><member name="M:Ns.Holder.Run(System.String)"><precondition cref="T:System.InvalidOperationException" condition="text is not null">Text is required.</precondition></member></members></doc>""";
        const string Error = "Invalid <precondition> cref 'T:System.InvalidOperationException' in 'Ns.Holder.Run(System.String)'.";

        using TestFolder Folder = new();
        string DocumentationPath = Folder.WriteText(Sample.DocumentationFileName, Documentation);
        string ContractPath = Folder.WriteText(Sample.ContractFileName, Sample.ValidEnvelope);

        using TestConsole Output = new();
        int Code = await Program.RunAsync(Output, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.ConversionError));
        Assert.That(Output.ErrorText, Is.EqualTo(Sample.Lines(Error)));
        Assert.That(Output.OutText, Is.Empty);
        Assert.That(Folder.ReadText(Sample.ContractFileName), Is.EqualTo(Sample.ValidEnvelope));
    }

    private static string[] CreateRealistic(TestFolder folder)
    {
        string DocumentationPath = folder.WriteText(DocumentationFileName, TestDataLoader.LoadText(TestDataLoader.RealisticDocumentation));
        string ContractPath = folder.WriteText(ContractFileName, Sample.Wrap(TestDataLoader.LoadText(TestDataLoader.RealisticContract)));

        return [DocumentationPath, ContractPath];
    }

    private static MethodContract? FindMethod(TestFolder folder, string typeSignature, string signature)
    {
        AssemblyContract Contract = Sample.ReadContract(folder.ReadText(ContractFileName));

        return Contract.Namespaces.SelectMany(p => p.Types)
                                  .Where(p => p.Signature == typeSignature)
                                  .SelectMany(p => p.Methods)
                                  .FirstOrDefault(p => p.Signature == signature);
    }
}
