using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Estrella.Web.TagHelpers;

[HtmlTargetElement("sge-icon")]
public sealed class IconoTagHelper : TagHelper
{
    public string Name { get; set; } = "";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "icon");
        output.Attributes.SetAttribute("aria-hidden", "true");
        output.Content.SetContent(Name);
    }
}
