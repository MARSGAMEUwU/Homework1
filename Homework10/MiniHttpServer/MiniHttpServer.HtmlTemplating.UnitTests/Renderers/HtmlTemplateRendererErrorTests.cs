namespace MiniHttpServer.HtmlTemplating.UnitTests.Renderers;

/// <summary>Тесты обработки некорректных шаблонов и моделей: ошибки должны быть понятными.</summary>
[TestClass]
public class HtmlTemplateRendererErrorTests
{
    private static string Render(string template, object? model = null)
    {
        return new HtmlTemplateRenderer().RenderFromString(template, model ?? new { });
    }

    [TestMethod]
    public void RenderFromString_MissingEndif_ThrowsSyntaxExceptionWithLine()
    {
        // Act
        var ex = AssertEx.Throws<TemplateSyntaxException>(() => Render("x\n$if(A)\ny", new { A = true }));

        // Assert
        StringAssert.Contains(ex.Message, "$endif");
        Assert.AreEqual(2, ex.Line);
    }

    [TestMethod]
    public void RenderFromString_MissingEndfor_ThrowsSyntaxException()
    {
        // Act
        var ex = AssertEx.Throws<TemplateSyntaxException>(() => Render("$foreach(var i in Items)${i}", new { Items = new[] { 1 } }));

        // Assert
        StringAssert.Contains(ex.Message, "$endfor");
    }

    [TestMethod]
    public void RenderFromString_EndifWithoutIf_ThrowsSyntaxException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render("abc$endif"));
    }

    [TestMethod]
    public void RenderFromString_EndforWithoutForeach_ThrowsSyntaxException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render("abc$endfor"));
    }

    [TestMethod]
    public void RenderFromString_ElseWithoutIf_ThrowsSyntaxException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render("abc$else<i>x</i>"));
    }

    [TestMethod]
    public void RenderFromString_DuplicateElse_ThrowsSyntaxException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render("$if(A)a$else<i>b</i>$else<i>c</i>$endif", new { A = true }));
    }

    [TestMethod]
    public void RenderFromString_EndforClosingIf_ThrowsSyntaxException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render("$if(A)a$endfor", new { A = true }));
    }

    [TestMethod]
    public void RenderFromString_EndifClosingForeach_ThrowsSyntaxException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render("$foreach(var i in Items)a$endif", new { Items = new[] { 1 } }));
    }

    [TestMethod]
    [DataRow("$foreach(Items)x$endfor")]
    [DataRow("$foreach(var i of Items)x$endfor")]
    [DataRow("$foreach()x$endfor")]
    [DataRow("$foreach(var i in )x$endfor")]
    public void RenderFromString_MalformedForeach_ThrowsSyntaxException(string template)
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render(template, new { Items = new[] { 1 } }));
    }

    [TestMethod]
    [DataRow("<p>${Name</p>")]
    [DataRow("<p>$if(IsActive</p>")]
    [DataRow("$if x$endif")]
    [DataRow("${1+1}")]
    [DataRow("${}")]
    [DataRow("$if()x$endif")]
    public void RenderFromString_MalformedConstruction_ThrowsSyntaxException(string template)
    {
        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render(template, new { Name = "x", IsActive = true }));
    }

    [TestMethod]
    public void RenderFromString_MissingProperty_ThrowsRenderExceptionWithPropertyName()
    {
        // Act
        var ex = AssertEx.Throws<TemplateRenderException>(() => Render("a\nb\n${Missing}", new { Name = "x" }));

        // Assert
        StringAssert.Contains(ex.Message, "Missing");
        Assert.AreEqual(3, ex.Line);
    }

    [TestMethod]
    public void RenderFromString_MissingNestedProperty_ThrowsRenderException()
    {
        // Act
        var ex = AssertEx.Throws<TemplateRenderException>(() => Render("${User.Phone}", new { User = new { Name = "x" } }));

        // Assert
        StringAssert.Contains(ex.Message, "Phone");
    }

    [TestMethod]
    public void RenderFromString_MissingPropertyInCondition_ThrowsRenderException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateRenderException>(() => Render("$if(Nope)x$endif", new { Name = "x" }));
    }

    [TestMethod]
    public void RenderFromString_LoopVariableUsedAfterLoop_ThrowsRenderException()
    {
        // Act / Assert
        AssertEx.Throws<TemplateRenderException>(
            () => Render("$foreach(var i in Items)${i}$endfor${i}", new { Items = new[] { 1 } }));
    }

    [TestMethod]
    public void RenderFromString_ForeachOverNonCollection_ThrowsRenderException()
    {
        // Act
        var ex = AssertEx.Throws<TemplateRenderException>(() => Render("$foreach(var c in Name)${c}$endfor", new { Name = "abc" }));

        // Assert
        StringAssert.Contains(ex.Message, "коллекц");
    }

    [TestMethod]
    public void RenderFromString_PropertyGetterThrows_WrapsExceptionInRenderException()
    {
        // Act
        var ex = AssertEx.Throws<TemplateRenderException>(() => Render("${Boom}", new ThrowingModel()));

        // Assert
        StringAssert.Contains(ex.Message, "boom");
        Assert.IsInstanceOfType(ex.InnerException, typeof(InvalidOperationException));
    }

    [TestMethod]
    public void RenderFromString_NullTemplate_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new HtmlTemplateRenderer().RenderFromString(null!, new { }));
    }

    [TestMethod]
    public void RenderFromString_NullModel_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new HtmlTemplateRenderer().RenderFromString("x", null!));
    }

    [TestMethod]
    public void RenderFromString_TooDeepNesting_ThrowsSyntaxException()
    {
        // Arrange
        string template = string.Concat(Enumerable.Repeat("$if(A)", 100)) + "x" + string.Concat(Enumerable.Repeat("$endif", 100));

        // Act / Assert
        AssertEx.Throws<TemplateSyntaxException>(() => Render(template, new { A = true }));
    }

    private sealed class ThrowingModel
    {
        public string Boom => throw new InvalidOperationException("boom");
    }
}
