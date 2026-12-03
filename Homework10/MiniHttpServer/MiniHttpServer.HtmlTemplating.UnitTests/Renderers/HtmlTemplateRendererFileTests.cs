namespace MiniHttpServer.HtmlTemplating.UnitTests.Renderers;

/// <summary>
/// Тесты методов, работающих с файлами. Используют временный каталог, который удаляется после каждого теста;
/// отделены от изолированных тестов рендеринга строк.
/// </summary>
[TestClass]
public class HtmlTemplateRendererFileTests
{
    private string _directory = string.Empty;

    [TestInitialize]
    public void CreateTemporaryDirectory()
    {
        _directory = Path.Combine(Path.GetTempPath(), "mhs-templating-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void DeleteTemporaryDirectory()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderFromFile_ExistingTemplate_ReturnsRenderedHtml()
    {
        // Arrange
        string path = Path.Combine(_directory, "profile.html");
        File.WriteAllText(path, "<h1>${Name}</h1>");
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

        // Act
        string result = renderer.RenderFromFile(path, new { Name = "Alex" });

        // Assert
        Assert.AreEqual("<h1>Alex</h1>", result);
    }

    [TestMethod]
    public void RenderFromFile_CyrillicTemplate_IsReadAsUtf8()
    {
        // Arrange
        string path = Path.Combine(_directory, "ru.html");
        File.WriteAllText(path, "<p>Привет, ${Name}!</p>", new System.Text.UTF8Encoding(false));

        // Act
        string result = new HtmlTemplateRenderer().RenderFromFile(path, new { Name = "Мир" });

        // Assert
        Assert.AreEqual("<p>Привет, Мир!</p>", result);
    }

    [TestMethod]
    public void RenderFromFile_MissingFile_ThrowsFileNotFoundException()
    {
        // Arrange
        string path = Path.Combine(_directory, "missing.html");

        // Act / Assert
        AssertEx.Throws<FileNotFoundException>(() => new HtmlTemplateRenderer().RenderFromFile(path, new { }));
    }

    [TestMethod]
    public void RenderFromFile_EmptyPath_ThrowsArgumentException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => new HtmlTemplateRenderer().RenderFromFile(" ", new { }));
    }

    [TestMethod]
    public void RenderFromFile_TemplateWithSyntaxError_ThrowsSyntaxException()
    {
        // Arrange
        string path = Path.Combine(_directory, "broken.html");
        File.WriteAllText(path, "$if(A)\nunclosed");

        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => new HtmlTemplateRenderer().RenderFromFile(path, new { A = true }));
    }

    [TestMethod]
    public void RenderToFile_ValidTemplate_WritesFileAndReturnsSameHtml()
    {
        // Arrange
        string input = Path.Combine(_directory, "in.html");
        string output = Path.Combine(_directory, "out.html");
        File.WriteAllText(input, "<p>${Name}</p>");

        // Act
        string result = new HtmlTemplateRenderer().RenderToFile(input, output, new { Name = "Alex" });

        // Assert
        Assert.AreEqual("<p>Alex</p>", result);
        Assert.AreEqual("<p>Alex</p>", File.ReadAllText(output));
    }

    [TestMethod]
    public void RenderToFile_OutputInMissingDirectory_CreatesDirectory()
    {
        // Arrange
        string input = Path.Combine(_directory, "in.html");
        string output = Path.Combine(_directory, "nested", "deeper", "out.html");
        File.WriteAllText(input, "x");

        // Act
        new HtmlTemplateRenderer().RenderToFile(input, output, new { });

        // Assert
        Assert.IsTrue(File.Exists(output));
    }

    [TestMethod]
    public void RenderToFile_MissingInput_DoesNotCreateOutputFile()
    {
        // Arrange
        string input = Path.Combine(_directory, "missing.html");
        string output = Path.Combine(_directory, "out.html");

        // Act
        AssertEx.Throws<FileNotFoundException>(() => new HtmlTemplateRenderer().RenderToFile(input, output, new { }));

        // Assert
        Assert.IsFalse(File.Exists(output));
    }

    [TestMethod]
    public void RenderToFile_OutputWithoutBom_StartsWithFirstCharacter()
    {
        // Arrange
        string input = Path.Combine(_directory, "in.html");
        string output = Path.Combine(_directory, "out.html");
        File.WriteAllText(input, "A");

        // Act
        new HtmlTemplateRenderer().RenderToFile(input, output, new { });

        // Assert
        CollectionAssert.AreEqual(new byte[] { (byte)'A' }, File.ReadAllBytes(output));
    }
}
