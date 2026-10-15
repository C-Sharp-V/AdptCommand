namespace CSharpV.Adpt.Command;

using System;

/// <summary>
/// Provides the services injected in the constructor of <see cref="Program"/>.
/// </summary>
/// <param name="files">The file operations.</param>
internal sealed class ApplicationServices(IFileOperations files) : IServiceProvider
{
    /// <inheritdoc/>
    public object? GetService(Type serviceType)
        => serviceType == typeof(IFileOperations) ? files : null;
}
