using Markdig;
using Microsoft.AspNetCore.Html;

namespace Histador.Services
{
    public static class MarkdownText
    {
        // Raw HTML in card text is escaped, not rendered.
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().Build();

        public static IHtmlContent ToHtml(string markdown) => new HtmlString(Markdown.ToHtml(markdown, Pipeline));
    }
}
