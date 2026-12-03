using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.UnitTests.Routing;

[TestClass]
public class RequestPathTests
{
    [TestMethod]
    [DataRow(null, "")]
    [DataRow("", "")]
    [DataRow("/", "")]
    [DataRow("connection", "/connection")]
    [DataRow("/connection/", "/connection")]
    [DataRow(" /a/b/ ", "/a/b")]
    public void NormalizeBasePath_VariousInputs_ReturnsCanonicalForm(string? input, string expected)
    {
        // Act
        string result = RequestPath.NormalizeBasePath(input);

        // Assert
        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("/connection/test/index", "/connection", "/test/index")]
    [DataRow("/connection/", "/connection", "/")]
    [DataRow("/connection", "/connection", "/")]
    [DataRow("/CONNECTION/x", "/connection", "/x")]
    [DataRow("/test/index", "", "/test/index")]
    [DataRow("/connectionx/y", "/connection", "/connectionx/y")]
    [DataRow("/other", "/connection", "/other")]
    public void StripBasePath_VariousInputs_RemovesOnlyWholeSegmentPrefix(string path, string basePath, string expected)
    {
        // Act
        string result = RequestPath.StripBasePath(path, basePath);

        // Assert
        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void StripBasePath_EmptyPath_ReturnsSlash()
    {
        // Act
        string result = RequestPath.StripBasePath(string.Empty, string.Empty);

        // Assert
        Assert.AreEqual("/", result);
    }

    [TestMethod]
    public void EncodePath_SpecialCharacters_AreEscapedPerSegment()
    {
        // Act
        string result = RequestPath.EncodePath("/a b/ä/ok");

        // Assert
        Assert.AreEqual("/a%20b/%C3%A4/ok", result);
    }

    [TestMethod]
    public void EncodePath_LineBreaks_CannotInjectHeaders()
    {
        // Act
        string result = RequestPath.EncodePath("/x\r\nSet-Cookie: a=b");

        // Assert
        Assert.IsFalse(result.Contains('\r'));
        Assert.IsFalse(result.Contains('\n'));
    }
}
