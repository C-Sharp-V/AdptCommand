namespace CSharpV.Adpt.Command.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal sealed class ApplicationServicesTests
{
    [Test]
    public void TestFileOperationsService()
    {
        FaultyFileOperations Files = new();
        ApplicationServices Services = new(Files);

        Assert.That(Services.GetService(typeof(IFileOperations)), Is.SameAs(Files));
    }

    [TestCase(typeof(string))]
    [TestCase(typeof(PhysicalFileOperations))]
    [TestCase(typeof(IServiceProvider))]
    public void TestOtherService(Type serviceType)
    {
        ApplicationServices Services = new(PhysicalFileOperations.Instance);

        Assert.That(Services.GetService(serviceType), Is.Null);
    }
}
