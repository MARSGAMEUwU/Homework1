using MiniHttpServer.Framework.Content;

namespace MiniHttpServer.Framework.UnitTests.Content;

[TestClass]
public class MimeTypeProviderTests
{
    [TestMethod]
    [DataRow(".html", "text/html")]
    [DataRow("index.html", "text/html")]
    [DataRow("page.htm", "text/html")]
    [DataRow("/a/b/style.css", "text/css")]
    [DataRow("app.JS", "text/javascript")]
    [DataRow("PHOTO.PNG", "image/png")]
    [DataRow("photo.jpeg", "image/jpeg")]
    [DataRow("photo.jpg", "image/jpeg")]
    [DataRow("logo.svg", "image/svg+xml")]
    [DataRow("font.woff2", "font/woff2")]
    [DataRow("data.json", "application/json")]
    [DataRow("favicon.ico", "image/x-icon")]
    [DataRow("css", "text/css")]
    public void GetMimeType_KnownExtension_ReturnsExpectedType(string input, string expected)
    {
        // Arrange
        IMimeTypeProvider provider = new MimeTypeProvider();

        // Act
        string result = provider.GetMimeType(input);

        // Assert
        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("file.xyz")]
    [DataRow("noextension")]
    [DataRow("archive.tar.gz")]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("dir.with.dots/file")]
    public void GetMimeType_UnknownExtension_ReturnsOctetStream(string input)
    {
        // Arrange
        IMimeTypeProvider provider = new MimeTypeProvider();

        // Act
        string result = provider.GetMimeType(input);

        // Assert
        Assert.AreEqual("application/octet-stream", result);
    }

    [TestMethod]
    [DataRow("index.html", "text/html; charset=utf-8")]
    [DataRow("style.css", "text/css; charset=utf-8")]
    [DataRow("app.js", "text/javascript; charset=utf-8")]
    [DataRow("data.json", "application/json; charset=utf-8")]
    [DataRow("logo.svg", "image/svg+xml; charset=utf-8")]
    [DataRow("image.png", "image/png")]
    [DataRow("video.mp4", "video/mp4")]
    [DataRow("unknown.bin", "application/octet-stream")]
    public void GetContentType_TextualTypesGetCharset_BinaryTypesDoNot(string input, string expected)
    {
        // Arrange
        IMimeTypeProvider provider = new MimeTypeProvider();

        // Act
        string result = provider.GetContentType(input);

        // Assert
        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Register_NewExtension_IsRecognized()
    {
        // Arrange
        var provider = new MimeTypeProvider();

        // Act
        provider.Register(".foo", "application/x-foo");

        // Assert
        Assert.AreEqual("application/x-foo", provider.GetMimeType("a.foo"));
    }

    [TestMethod]
    public void Register_ExtensionWithoutDot_IsNormalized()
    {
        // Arrange
        var provider = new MimeTypeProvider();

        // Act
        provider.Register("bar", "application/x-bar");

        // Assert
        Assert.AreEqual("application/x-bar", provider.GetMimeType("file.bar"));
    }

    [TestMethod]
    public void Register_ExistingExtension_OverridesType()
    {
        // Arrange
        var provider = new MimeTypeProvider();

        // Act
        provider.Register(".html", "text/x-custom");

        // Assert
        Assert.AreEqual("text/x-custom", provider.GetMimeType("index.html"));
    }

    [TestMethod]
    public void Register_InOneInstance_DoesNotAffectOtherInstances()
    {
        // Arrange
        var first = new MimeTypeProvider();
        var second = new MimeTypeProvider();

        // Act
        first.Register(".foo", "application/x-foo");

        // Assert
        Assert.AreEqual("application/octet-stream", second.GetMimeType("a.foo"));
    }

    [TestMethod]
    public void Register_EmptyArguments_ThrowsArgumentException()
    {
        // Arrange
        var provider = new MimeTypeProvider();

        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => provider.Register(" ", "x/y"));
        AssertEx.Throws<ArgumentException>(() => provider.Register(".x", " "));
    }
}
