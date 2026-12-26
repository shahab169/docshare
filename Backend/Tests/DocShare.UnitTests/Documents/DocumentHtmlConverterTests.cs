using DocShare.Infrastructure.Documents;

namespace DocShare.UnitTests.Documents;

public class DocumentHtmlConverterTests
{
    private readonly DocumentHtmlConverter _html = new();

    [Theory]
    [InlineData("<h1>Title</h1><p><strong>b</strong> <em>i</em> <u>u</u></p>")]
    [InlineData("<ul><li><p>one</p></li></ul><ol><li><p>two</p></li></ol>")]
    [InlineData("<p>line<br>break</p>")]
    public void Sanitize_KeepsTheEditorsFormatting(string html) => Assert.Equal(html, _html.Sanitize(html));

    [Theory]
    [InlineData("<p>a<script>alert(1)</script></p>", "<p>a</p>")]
    [InlineData("<p onclick=\"alert(1)\" style=\"color:red\">a</p>", "<p>a</p>")]
    [InlineData("<p><img src=x onerror=alert(1)>a</p>", "<p>a</p>")]
    [InlineData("<p><a href=\"javascript:alert(1)\">a</a></p>", "<p><a>a</a></p>")]
    [InlineData("<div>kept <span>text</span></div>", "kept text")]
    [InlineData("<p>a\0b</p>", "<p>ab</p>")]
    public void Sanitize_RemovesEverythingElse(string html, string expected) => Assert.Equal(expected, _html.Sanitize(html));

    [Fact]
    public void FromMarkdown_KeepsTheFormatting()
    {
        var html = _html.FromMarkdown("# Plan\n\n**Bold** and *italic*\n\n- one\n- two\n\n1. first\n");

        Assert.Contains("<h1>Plan</h1>", html);
        Assert.Contains("<strong>Bold</strong> and <em>italic</em>", html);
        Assert.Contains("<li>one</li>", html);
        Assert.Contains("<ol>", html);
    }

    [Fact]
    public void FromMarkdown_ShowsRawHtmlAsText()
        => Assert.DoesNotContain("<script", _html.FromMarkdown("Hi <script>alert(1)</script>\n\n<script>alert(2)</script>"));

    [Fact]
    public void FromPlainText_KeepsParagraphsAndLines_AndEscapesHtml()
        => Assert.Equal("<p>one<br>two</p><p>1 &lt; 2 &amp; 3</p>", _html.FromPlainText("one\r\ntwo\r\n\r\n\r\n1 < 2 & 3\r\n"));
}
