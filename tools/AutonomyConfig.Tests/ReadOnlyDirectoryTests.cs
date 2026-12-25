using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using EscapeReality.Agent;
using Xunit;

[Trait("suite", "intended")]
public sealed class ReadOnlyDirectoryTests
{
    [Fact]
    public void SaveReportsReadOnlyDirectory()
    {
        using var dir = new TempDir();
        var info = new DirectoryInfo(dir.Path);
        var original = info.GetAccessControl();
        var denied = info.GetAccessControl();
        using var identity = WindowsIdentity.GetCurrent();
        denied.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.CreateFiles, AccessControlType.Deny));
        try
        {
            info.SetAccessControl(denied);
            Assert.Throws<UnauthorizedAccessException>(() => File.WriteAllText(dir.File("probe"), "x"));
            var method = typeof(AutonomyConfig).GetMethod(nameof(AutonomyConfig.Save), new[] { typeof(string) });
            Assert.NotNull(method);
            object? result = null;
            var error = Record.Exception(() => { result = method.Invoke(new AutonomyConfig(), new object[] { dir.File() }); });
            var cause = (error as TargetInvocationException)?.InnerException;
            Assert.True(cause is IOException or UnauthorizedAccessException
            || result is false
            || result is string message && !string.IsNullOrWhiteSpace(message)
            || result is IEnumerable<string> warnings && warnings.Any(s => !string.IsNullOrWhiteSpace(s)),
            "Save must report the denied write");
            Assert.False(File.Exists(dir.File()));

        }
        finally
        {
            info.SetAccessControl(original);
        }
    }
}