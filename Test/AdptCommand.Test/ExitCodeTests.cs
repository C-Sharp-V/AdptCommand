namespace CSharpV.Adpt.Command.Test;

using NUnit.Framework;

[TestFixture]
internal sealed class ExitCodeTests
{
    [TestCase(ExitCode.Success, 0)]
    [TestCase(ExitCode.InvalidCommandLine, 1)]
    [TestCase(ExitCode.NoDocumentationFile, -1)]
    [TestCase(ExitCode.CannotCreateContractFile, -2)]
    [TestCase(ExitCode.ContractInitFailed, -3)]
    [TestCase(ExitCode.FileOpenError, -4)]
    [TestCase(ExitCode.ConversionError, -5)]
    [TestCase(ExitCode.WriteContractError, -6)]
    [TestCase(ExitCode.InvalidContractFormat, -7)]
    [TestCase(ExitCode.Canceled, -8)]
    [TestCase(ExitCode.PatternFileError, -9)]
    public void TestValue(ExitCode code, int expected)
        => Assert.That((int)code, Is.EqualTo(expected));
}
