namespace CSharpV.Adpt.Command.Test;

using NUnit.Framework;

[TestFixture]
internal sealed class ExitCodeTests
{
    [TestCase(ExitCode.Success, 0)]
    [TestCase(ExitCode.InvalidCommandLine, 1)]
    [TestCase(ExitCode.NoDocumentationFile, 2)]
    [TestCase(ExitCode.CannotCreateContractFile, 3)]
    [TestCase(ExitCode.ContractInitFailed, 4)]
    [TestCase(ExitCode.FileOpenError, 5)]
    [TestCase(ExitCode.ConversionError, 6)]
    [TestCase(ExitCode.WriteContractError, 7)]
    [TestCase(ExitCode.InvalidContractFormat, 8)]
    [TestCase(ExitCode.Canceled, 9)]
    [TestCase(ExitCode.PatternFileError, 10)]
    public void TestValue(ExitCode code, int expected)
        => Assert.That((int)code, Is.EqualTo(expected));
}
