namespace CSharpV.Adpt.Command.Test;

using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;

[TestFixture]
internal sealed class MainTests
{
    // NonParallelizable is required because the test accesses the global console.
    [Test]
    [NonParallelizable]
    public void TestHelp()
    {
        const string Description = "Converts a documentation file to a code contract file, or merges it into an existing one to update method preconditions and postconditions.";

        using StringWriter Out = new(CultureInfo.InvariantCulture);
        int Code = RunMain(Out, TextWriter.Null, ["--help"]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Out.ToString(), Does.StartWith(Description));
    }

    // NonParallelizable is required because the test accesses the global console.
    [Test]
    [NonParallelizable]
    public void TestNoDocumentationFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using StringWriter Error = new(CultureInfo.InvariantCulture);
        int Code = RunMain(TextWriter.Null, Error, [DocumentationPath, ContractPath]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Error.ToString(), Is.EqualTo(Sample.Lines($"File '{DocumentationPath}' does not exist.")));
    }

    // Program.Main writes to the process console, so it is redirected during the call and restored after.
    private static int RunMain(TextWriter output, TextWriter error, string[] arguments)
    {
        TextWriter OriginalOut = Console.Out;
        TextWriter OriginalError = Console.Error;

        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            return Program.Main(arguments);
        }
        finally
        {
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalError);
        }
    }
}
