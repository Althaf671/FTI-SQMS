using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ganss.Xss;

namespace FTI.SQMS.Web.SharedKernel.Extensions;

public static class RichTextHelper
{
    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    private static HtmlSanitizer CreateSanitizer()
    {
        var s = new HtmlSanitizer();
        s.AllowedSchemes.Add("mailto");
        return s;
    }

    public static string SanitizeJson(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var trimmed = raw.Trim();

        if (trimmed.StartsWith('{'))
        {
            try
            {
                var node = JsonNode.Parse(trimmed) as JsonObject;
                if (node is not null && node.ContainsKey("html"))
                {
                    var html = node["html"]?.GetValue<string>() ?? string.Empty;
                    node["html"] = Sanitizer.Sanitize(html);
                    return node.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
                }
            }
            catch (JsonException)
            {
                // Fallback ke sanitasi biasa jika bukan JSON valid
            }
        }

        return Sanitizer.Sanitize(trimmed);
    }

    public static string ToSafeHtml(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
            return string.Empty;

        var trimmed = stored.Trim();

        if (trimmed.StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                if (doc.RootElement.TryGetProperty("html", out var htmlProp))
                {
                    var sanitized = Sanitizer.Sanitize(htmlProp.GetString() ?? string.Empty);
                    return sanitized.Replace("&nbsp;", " ");
                }
            }
            catch (JsonException)
            {
                // Fallback ke teks biasa
            }
        }

        return $"<p>{WebUtility.HtmlEncode(trimmed).Replace("\n", "<br />")}</p>";
    }
}
