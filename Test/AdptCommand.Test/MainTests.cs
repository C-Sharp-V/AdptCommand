namespace CSharpV.Adpt.Command.Test;

using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;

[TestFixture]
internal sealed class MainTests
{
    // NonParallelizable is required because the test accesses the global console.
    [Test]
    [NonParallelizable]
    public async Task TestHelp()
    {
        const string Description = "Converts a documentation file to a code contract file, or merges it into an existing one to update method preconditions and postconditions.";

        using StringWriter Out = new(CultureInfo.InvariantCulture);
        int Code = await RunMainAsync(Out, TextWriter.Null, ["--help"]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.Success));
        Assert.That(Out.ToString(), Does.StartWith(Description));
    }

    // NonParallelizable is required because the test accesses the global console.
    [Test]
    [NonParallelizable]
    public async Task TestNoDocumentationFile()
    {
        using TestFolder Folder = new();
        string DocumentationPath = Folder.GetPath(Sample.DocumentationFileName);
        string ContractPath = Folder.GetPath(Sample.ContractFileName);

        using StringWriter Error = new(CultureInfo.InvariantCulture);
        int Code = await RunMainAsync(TextWriter.Null, Error, [DocumentationPath, ContractPath]).ConfigureAwait(false);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Code, Is.EqualTo((int)ExitCode.NoDocumentationFile));
        Assert.That(Error.ToString(), Is.EqualTo(Sample.Lines($"File '{DocumentationPath}' does not exist.")));
    }

    // Program.Main writes to the process console, so it is redirected during the call and restored after.
    private static async Task<int> RunMainAsync(TextWriter output, TextWriter error, string[] arguments)
    {
        TextWriter OriginalOut = Console.Out;
        TextWriter OriginalError = Console.Error;

        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            return await Program.Main(arguments).ConfigureAwait(false);
        }
        finally
        {
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalError);
        }
    }
}
