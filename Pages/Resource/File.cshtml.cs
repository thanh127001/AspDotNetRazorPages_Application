using System.Globalization;
using System.Text;
using Application.Models;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Application.Pages.Resource;

[AllowAnonymous]
public class FileModel : AppPageModel
{
    private readonly IAppCoreService _appCoreService;
    private const string DefaultCulture = "en";

    public FileModel(IAppCoreService appCoreService)
    {
        _appCoreService = appCoreService;
    }

    public async Task<IActionResult> OnGetAsync(
        string? code,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return NotFound();
        }

        code = code.Trim();

        // GetResourcesAsync(pattern) returns the exact code and its descendants.
        // Select only the exact code for this file endpoint.
        var result = await _appCoreService.GetResourcesAsync(
            code,
            cancellationToken);

        if (!result.Success)
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        if (result.Data is null)
        {
            return NotFound();
        }

        var candidates = GetCultureCandidates();

        AppResourceModel? resource = null;

        foreach (var culture in candidates)
        {
            resource = result.Data.FirstOrDefault(x =>
                string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.Culture, culture, StringComparison.OrdinalIgnoreCase));

            if (resource is not null)
            {
                break;
            }
        }

        if (resource is null)
        {
            return NotFound();
        }

        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        Response.Headers["X-Content-Type-Options"] = "nosniff";

        var type = resource.Type.Trim().ToUpperInvariant();

        var contentType = type switch
        {
            "TEXT" => "text/plain; charset=utf-8",
            "HTML" => "text/html; charset=utf-8",
            "CSS" => "text/css; charset=utf-8",
            "JS" => "text/javascript; charset=utf-8",
            "JSON" => "application/json; charset=utf-8",
            "XML" => "application/xml; charset=utf-8",
            "PNG" => "image/png",
            "JPG" => "image/jpeg",
            "SVG" => "image/svg+xml",
            _ => null
        };

        if (contentType is null)
        {
            return StatusCode(
                StatusCodes.Status415UnsupportedMediaType);
        }

        // Text resources are returned as UTF-8 content.
        if (type is "TEXT" or "HTML" or "CSS" or "JS" or "JSON" or "XML")
        {
            return Content(
                resource.Value ?? string.Empty,
                contentType,
                Encoding.UTF8);
        }

        // SVG may be stored as plain XML or as a Base64 Data URL.
        if (type == "SVG" &&
            resource.Value.TrimStart().StartsWith("<", StringComparison.Ordinal))
        {
            return Content(
                resource.Value,
                contentType,
                Encoding.UTF8);
        }

        // Image resources are stored in Value as Base64 or Base64 Data URL.
        if (!TryDecodeBase64(resource.Value, out var bytes))
        {
            return BadRequest("The resource does not contain valid Base64 image data.");
        }

        return File(bytes, contentType);
    }

    private static List<string> GetCultureCandidates()
    {
        var cultures = new List<string>();

        var current = CultureInfo.CurrentUICulture;

        while (!current.Equals(CultureInfo.InvariantCulture))
        {
            if (!string.IsNullOrWhiteSpace(current.Name) &&
                !cultures.Contains(current.Name, StringComparer.OrdinalIgnoreCase))
            {
                cultures.Add(current.Name);
            }

            current = current.Parent;
        }

        if (!cultures.Contains(DefaultCulture, StringComparer.OrdinalIgnoreCase))
        {
            cultures.Add(DefaultCulture);
        }

        return cultures;
    }

    private static bool TryDecodeBase64(string? value, out byte[] bytes)
    {
        bytes = Array.Empty<byte>();

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var base64 = value.Trim();

        // Accept Data URLs such as data:image/png;base64,...
        if (base64.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var commaIndex = base64.IndexOf(',');

            if (commaIndex < 0 ||
                !base64[..commaIndex].EndsWith(
                    ";base64",
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            base64 = base64[(commaIndex + 1)..];
        }

        try
        {
            bytes = Convert.FromBase64String(base64);
            return bytes.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
