namespace MiniHttpServer.HtmlTemplating.UnitTests.Renderers;

/// <summary>Тесты подстановок, условий и циклов. Полностью изолированы: файлы и сеть не используются.</summary>
[TestClass]
public class HtmlTemplateRendererTests
{
    private static string Render(string template, object model)
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        return renderer.RenderFromString(template, model);
    }

    // ---------- подстановка значений ----------

    [TestMethod]
    public void Example_ValidCondition_Passes()
    {
        Assert.IsTrue(true);
    }

    [TestMethod]
    public void RenderFromString_ValidProperty_ReplacesPlaceholder()
    {
        // Arrange
        string template = "<h1>${Name}</h1>";
        var model = new { Name = "Alex" };

        // Act
        string result = Render(template, model);

        // Assert
        Assert.AreEqual("<h1>Alex</h1>", result);
    }

    [TestMethod]
    public void RenderFromString_MultipleProperties_ReplacesAllPlaceholders()
    {
        // Arrange
        string template = "<h1>${Name}</h1><p>${Age}</p><p>${Email}</p>";
        var model = new { Name = "Alex", Age = 20, Email = "alex@example.com" };

        // Act
        string result = Render(template, model);

        // Assert
        Assert.AreEqual("<h1>Alex</h1><p>20</p><p>alex@example.com</p>", result);
    }

    [TestMethod]
    public void RenderFromString_RepeatedProperty_ReplacesEveryOccurrence()
    {
        // Arrange
        var model = new { Name = "Alex" };

        // Act
        string result = Render("${Name} и ${Name}, ${Name}!", model);

        // Assert
        Assert.AreEqual("Alex и Alex, Alex!", result);
    }

    [TestMethod]
    public void RenderFromString_NestedProperty_ReadsValueFromInnerObject()
    {
        // Arrange
        var model = new { User = new { Name = "Alex", Email = "alex@example.com" } };

        // Act
        string result = Render("<p>${User.Name}</p><p>${User.Email}</p>", model);

        // Assert
        Assert.AreEqual("<p>Alex</p><p>alex@example.com</p>", result);
    }

    [TestMethod]
    public void RenderFromString_EmptyTemplate_ReturnsEmptyString()
    {
        // Arrange
        var model = new { Name = "Alex" };

        // Act
        string result = Render(string.Empty, model);

        // Assert
        Assert.AreEqual(string.Empty, result);
    }

    [TestMethod]
    public void RenderFromString_TemplateWithoutPlaceholders_ReturnsUnchangedText()
    {
        // Arrange
        string template = "<p>Просто текст, цена: $5</p>";

        // Act
        string result = Render(template, new { });

        // Assert
        Assert.AreEqual(template, result);
    }

    [TestMethod]
    public void RenderFromString_SpacesInsideBraces_AreIgnored()
    {
        // Act
        string result = Render("${ Name }", new { Name = "Alex" });

        // Assert
        Assert.AreEqual("Alex", result);
    }

    [TestMethod]
    public void RenderFromString_NullPropertyValue_RendersEmptyString()
    {
        // Act
        string result = Render("[${Name}]", new { Name = (string?)null });

        // Assert
        Assert.AreEqual("[]", result);
    }

    [TestMethod]
    public void RenderFromString_NullInMiddleOfPath_RendersEmptyString()
    {
        // Act
        string result = Render("[${User.Name}]", new { User = (object?)null });

        // Assert
        Assert.AreEqual("[]", result);
    }

    [TestMethod]
    public void RenderFromString_HtmlInValue_IsEncoded()
    {
        // Arrange
        var model = new { Name = "<script>alert(1)</script>" };

        // Act
        string result = Render("<p>${Name}</p>", model);

        // Assert
        Assert.AreEqual("<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>", result);
    }

    [TestMethod]
    public void RenderFromString_AmpersandAndQuotes_AreEncoded()
    {
        // Act
        string result = Render("${Text}", new { Text = "Tom & \"Jerry\"" });

        // Assert
        Assert.AreEqual("Tom &amp; &quot;Jerry&quot;", result);
    }

    [TestMethod]
    public void RenderFromString_FractionalNumber_UsesInvariantCulture()
    {
        // Act
        string result = Render("${Price}", new { Price = 1.5 });

        // Assert
        Assert.AreEqual("1.5", result);
    }

    [TestMethod]
    public void RenderFromString_DictionaryModel_ReadsValuesByKey()
    {
        // Arrange
        var model = new Dictionary<string, object?> { ["Name"] = "Alex", ["Age"] = 20 };

        // Act
        string result = Render("${Name}, ${Age}", model);

        // Assert
        Assert.AreEqual("Alex, 20", result);
    }

    [TestMethod]
    public void RenderFromString_CollectionCountProperty_IsAvailable()
    {
        // Arrange
        var model = new { Items = new List<int> { 1, 2, 3 } };

        // Act
        string result = Render("${Items.Count}", model);

        // Assert
        Assert.AreEqual("3", result);
    }

    [TestMethod]
    public void RenderFromString_EscapedDollar_OutputsLiteralPlaceholder()
    {
        // Act
        string result = Render("console.log($${Name});", new { Name = "x" });

        // Assert
        Assert.AreEqual("console.log(${Name});", result);
    }

    // ---------- условия ----------

    [TestMethod]
    public void RenderFromString_TrueCondition_RendersIfBlock()
    {
        // Act
        string result = Render("$if(IsActive)<b>активен</b>$endif", new { IsActive = true });

        // Assert
        Assert.AreEqual("<b>активен</b>", result);
    }

    [TestMethod]
    public void RenderFromString_FalseCondition_SkipsIfBlock()
    {
        // Act
        string result = Render("A$if(IsActive)B$endif C", new { IsActive = false });

        // Assert
        Assert.AreEqual("A C", result);
    }

    [TestMethod]
    public void RenderFromString_IfElseWithTrueCondition_RendersOnlyIfBranch()
    {
        // Act
        string result = Render("$if(Flag)<b>yes</b>$else<i>no</i>$endif", new { Flag = true });

        // Assert
        Assert.AreEqual("<b>yes</b>", result);
    }

    [TestMethod]
    public void RenderFromString_IfElseWithFalseCondition_RendersOnlyElseBranch()
    {
        // Act
        string result = Render("$if(Flag)<b>yes</b>$else<i>no</i>$endif", new { Flag = false });

        // Assert
        Assert.AreEqual("<i>no</i>", result);
    }

    [TestMethod]
    public void RenderFromString_NegatedCondition_InvertsValue()
    {
        // Act
        string result = Render("$if(!IsActive)off$endif", new { IsActive = false });

        // Assert
        Assert.AreEqual("off", result);
    }

    [TestMethod]
    public void RenderFromString_DirectivesOnSeparateLines_DoNotLeaveBlankLines()
    {
        // Arrange
        string template = "$if(IsActive)\n<p>on</p>\n$else\n<p>off</p>\n$endif\n";

        // Act
        string active = Render(template, new { IsActive = true });
        string inactive = Render(template, new { IsActive = false });

        // Assert
        Assert.AreEqual("<p>on</p>\n", active);
        Assert.AreEqual("<p>off</p>\n", inactive);
    }

    [TestMethod]
    public void RenderFromString_WindowsLineEndings_AreHandledLikeUnix()
    {
        // Arrange
        string template = "$if(Flag)\r\n<p>ok</p>\r\n$endif\r\n";

        // Act
        string result = Render(template, new { Flag = true });

        // Assert
        Assert.AreEqual("<p>ok</p>\r\n", result);
    }

    [TestMethod]
    public void RenderFromString_NestedConditions_EvaluateIndependently()
    {
        // Arrange
        string template = "$if(A)$if(B)AB$else<i>A!B</i>$endif$else<i>!A</i>$endif";

        // Act / Assert
        Assert.AreEqual("AB", Render(template, new { A = true, B = true }));
        Assert.AreEqual("<i>A!B</i>", Render(template, new { A = true, B = false }));
        Assert.AreEqual("<i>!A</i>", Render(template, new { A = false, B = true }));
    }

    [TestMethod]
    public void RenderFromString_ConditionOnNestedProperty_ReadsInnerValue()
    {
        // Act
        string result = Render("$if(User.IsActive)on$else<i>off</i>$endif", new { User = new { IsActive = true } });

        // Assert
        Assert.AreEqual("on", result);
    }

    [TestMethod]
    [DataRow(null, "F")]
    [DataRow("", "F")]
    [DataRow("text", "T")]
    [DataRow(0, "F")]
    [DataRow(5, "T")]
    [DataRow(true, "T")]
    [DataRow(false, "F")]
    public void RenderFromString_ConditionValue_FollowsTruthinessRules(object? value, string expected)
    {
        // Arrange
        var model = new Dictionary<string, object?> { ["V"] = value };

        // Act
        string result = Render("$if(V)T$else<i>F</i>$endif", model);

        // Assert
        Assert.AreEqual(expected, result.Replace("<i>", string.Empty).Replace("</i>", string.Empty));
    }

    [TestMethod]
    public void RenderFromString_EmptyCollectionCondition_IsFalse()
    {
        // Arrange
        var model = new { Items = new List<int>() };

        // Act
        string result = Render("$if(Items)has$else<i>none</i>$endif", model);

        // Assert
        Assert.AreEqual("<i>none</i>", result);
    }

    // ---------- циклы ----------

    [TestMethod]
    public void RenderFromString_Collection_RendersAllItems()
    {
        // Arrange
        string template = "<ul>\n$foreach(var item in Items)\n<li>${item.Name}</li>\n$endfor\n</ul>";
        var model = new { Items = new[] { new { Name = "A" }, new { Name = "B" } } };

        // Act
        string result = Render(template, model);

        // Assert
        Assert.AreEqual("<ul>\n<li>A</li>\n<li>B</li>\n</ul>", result);
    }

    [TestMethod]
    public void RenderFromString_CollectionOfPrimitives_RendersItemItself()
    {
        // Act
        string result = Render("$foreach(var n in Numbers)${n},$endfor", new { Numbers = new[] { 1, 2, 3 } });

        // Assert
        Assert.AreEqual("1,2,3,", result);
    }

    [TestMethod]
    public void RenderFromString_ForeachWithoutVarKeyword_Works()
    {
        // Act
        string result = Render("$foreach(n in Numbers)${n};$endfor", new { Numbers = new[] { 7, 8 } });

        // Assert
        Assert.AreEqual("7;8;", result);
    }

    [TestMethod]
    public void RenderFromString_EmptyCollection_ReturnsNoItems()
    {
        // Act
        string result = Render("<ul>$foreach(var i in Items)<li>${i}</li>$endfor</ul>", new { Items = new List<string>() });

        // Assert
        Assert.AreEqual("<ul></ul>", result);
    }

    [TestMethod]
    public void RenderFromString_NullCollection_ReturnsNoItems()
    {
        // Act
        string result = Render("<ul>$foreach(var i in Items)<li>${i}</li>$endfor</ul>", new { Items = (string[]?)null });

        // Assert
        Assert.AreEqual("<ul></ul>", result);
    }

    [TestMethod]
    public void RenderFromString_NestedLoops_RenderInnerCollectionForEachOuterItem()
    {
        // Arrange
        string template = "$foreach(var row in Rows)[$foreach(var c in row.Cells)${c}$endfor]$endfor";
        var model = new { Rows = new[] { new { Cells = new[] { 1, 2 } }, new { Cells = new[] { 3 } } } };

        // Act
        string result = Render(template, model);

        // Assert
        Assert.AreEqual("[12][3]", result);
    }

    [TestMethod]
    public void RenderFromString_ModelPropertyInsideLoop_IsStillAvailable()
    {
        // Act
        string result = Render("$foreach(var i in Items)${Prefix}${i} $endfor", new { Prefix = "#", Items = new[] { 1, 2 } });

        // Assert
        Assert.AreEqual("#1 #2 ", result);
    }

    [TestMethod]
    public void RenderFromString_ConditionInsideLoop_UsesCurrentItem()
    {
        // Arrange
        string template =
            "<ul>\n" +
            "$foreach(var user in Users)\n" +
            "$if(user.IsActive)\n" +
            "<li>${user.Name} — активен</li>\n" +
            "$else\n" +
            "<li>${user.Name} — неактивен</li>\n" +
            "$endif\n" +
            "$endfor\n" +
            "</ul>";
        var model = new
        {
            Users = new[]
            {
                new { Name = "Alex", IsActive = true },
                new { Name = "Bob", IsActive = false }
            }
        };

        // Act
        string result = Render(template, model);

        // Assert
        Assert.AreEqual("<ul>\n<li>Alex — активен</li>\n<li>Bob — неактивен</li>\n</ul>", result);
    }

    [TestMethod]
    public void RenderFromString_LoopInsideCondition_RendersOnlyWhenConditionTrue()
    {
        // Arrange
        string template = "$if(Show)$foreach(var i in Items)${i}$endfor$else<i>hidden</i>$endif";

        // Act
        string shown = Render(template, new { Show = true, Items = new[] { 1, 2 } });
        string hidden = Render(template, new { Show = false, Items = new[] { 1, 2 } });

        // Assert
        Assert.AreEqual("12", shown);
        Assert.AreEqual("<i>hidden</i>", hidden);
    }

    [TestMethod]
    public void RenderFromString_LoopItemWithHtml_IsEncoded()
    {
        // Act
        string result = Render("$foreach(var s in Items)<li>${s}</li>$endfor", new { Items = new[] { "<b>x</b>" } });

        // Assert
        Assert.AreEqual("<li>&lt;b&gt;x&lt;/b&gt;</li>", result);
    }

    [TestMethod]
    public void RenderFromString_SameRendererUsedFromManyThreads_ProducesCorrectResults()
    {
        // Arrange
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();

        // Act
        Parallel.For(0, 200, i =>
        {
            string result = renderer.RenderFromString("$foreach(var n in Numbers)${n}-$endfor${Id}", new { Id = i, Numbers = new[] { 1, 2 } });
            if (result != "1-2-" + i)
            {
                failures.Add(result);
            }
        });

        // Assert
        Assert.AreEqual(0, failures.Count);
    }
}
