using MiniHttpServer.Framework.Content;

namespace MiniHttpServer.Framework.UnitTests.Content;

[TestClass]
public class PathGuardTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "mhs-guard-root", "site");

    [TestMethod]
    public void TryResolve_SimpleFile_ReturnsPathInsideRoot()
    {
        // Act
        bool ok = PathGuard.TryResolve(Root, "/index.html", out string full);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(Path.Combine(Path.GetFullPath(Root), "index.html"), full);
    }

    [TestMethod]
    public void TryResolve_NestedPath_ReturnsPathInsideRoot()
    {
        // Act
        bool ok = PathGuard.TryResolve(Root, "/a/b/c.txt", out string full);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(Path.Combine(Path.GetFullPath(Root), "a", "b", "c.txt"), full);
    }

    [TestMethod]
    public void TryResolve_RootPath_ReturnsRootDirectory()
    {
        // Act
        bool ok = PathGuard.TryResolve(Root, "/", out string full);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(Path.GetFullPath(Root).TrimEnd(Path.DirectorySeparatorChar), full.TrimEnd(Path.DirectorySeparatorChar));
    }

    [TestMethod]
    [DataRow("/../secret.txt")]
    [DataRow("/a/../../secret.txt")]
    [DataRow("/../../../../etc/passwd")]
    [DataRow("../secret.txt")]
    [DataRow("/../site-evil/index.html")]
    public void TryResolve_PathEscapingRoot_ReturnsFalse(string path)
    {
        // Act
        bool ok = PathGuard.TryResolve(Root, path, out string full);

        // Assert
        Assert.IsFalse(ok);
        Assert.AreEqual(string.Empty, full);
    }

    [TestMethod]
    public void TryResolve_DotDotThatStaysInsideRoot_IsAllowed()
    {
        // Act
        bool ok = PathGuard.TryResolve(Root, "/a/../b.txt", out string full);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(Path.Combine(Path.GetFullPath(Root), "b.txt"), full);
    }

    [TestMethod]
    public void TryResolve_AbsolutePathInRequest_IsTreatedAsRelativeToRoot()
    {
        // Act
        bool ok = PathGuard.TryResolve(Root, "/etc/passwd", out string full);

        // Assert
        Assert.IsTrue(ok);
        Assert.IsTrue(full.StartsWith(Path.GetFullPath(Root)));
    }

    [TestMethod]
    public void TryResolve_NullCharacter_ReturnsFalse()
    {
        // Act
        bool ok = PathGuard.TryResolve(Root, "/index\0.html", out _);

        // Assert
        Assert.IsFalse(ok);
    }

    [TestMethod]
    public void TryResolve_EmptyRoot_ReturnsFalse()
    {
        // Act
        bool ok = PathGuard.TryResolve(string.Empty, "/index.html", out _);

        // Assert
        Assert.IsFalse(ok);
    }
}
