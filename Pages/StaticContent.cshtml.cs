// using Application.Services;
// using Microsoft.AspNetCore.Mvc;
// using System.Text.Encodings.Web;
// using System.Text.RegularExpressions;

// namespace Application.Pages;

// public class StaticContentModel : AppPageModel
// {
//     private readonly IWebHostEnvironment _environment;
//     private readonly IAppCoreService _core;

//     public StaticContentModel(
//         IWebHostEnvironment environment,
//         IAppCoreService core)
//     {
//         _environment = environment;
//         _core = core;
//     }

//     [BindProperty(SupportsGet = true)]
//     public string Code { get; set; } = string.Empty;

//     public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
//     {
//         ResolveCulture();

//         var resource = await _core.GetResourceValueAsync(
//             Code,
//             cancellationToken: cancellationToken
//         );

//         if (!resource.HasValue ||
//             string.IsNullOrWhiteSpace(resource.Value))
//         {
//             return NotFound();
//         }

//         try
//         {
//             var fileUrl = resource.Value.Trim();

//             // Validate URL prefix
//             const string prefix = "/Files/";

//             if (!fileUrl.StartsWith(
//                 prefix,
//                 StringComparison.Ordinal))
//             {
//                 return NotFound();
//             }

//             // Get relative file path
//             var relativePath = fileUrl[prefix.Length..];

//             var segments = relativePath.Split('/');

//             if (segments.Any(x =>
//                 string.IsNullOrWhiteSpace(x) ||
//                 x == "." ||
//                 x == ".." ||
//                 x.Contains('\\') ||
//                 x.Contains(':') ||
//                 x.Contains('%') ||
//                 x.Contains('?') ||
//                 x.Contains('#')))
//             {
//                 return NotFound();
//             }

//             // Physical root directory
//             var rootPath = Path.GetFullPath(
//                 Path.Combine(
//                     _environment.ContentRootPath,
//                     "AppData",
//                     "Files"
//                 )
//             );

//             // Convert URL to physical path
//             var filePath = Path.GetFullPath(
//                 Path.Combine(rootPath, relativePath)
//             );

//             // Prevent path traversal
//             var comparison = OperatingSystem.IsWindows()
//                 ? StringComparison.OrdinalIgnoreCase
//                 : StringComparison.Ordinal;

//             if (!filePath.StartsWith(
//                 rootPath + Path.DirectorySeparatorChar,
//                 comparison))
//             {
//                 return NotFound();
//             }

//             // Reject symbolic links and reparse points
//             var currentPath = rootPath;

//             if ((System.IO.File.GetAttributes(currentPath) &
//                 FileAttributes.ReparsePoint) != 0)
//             {
//                 return NotFound();
//             }

//             foreach (var segment in segments)
//             {
//                 currentPath = Path.Combine(currentPath, segment);

//                 if ((System.IO.File.GetAttributes(currentPath) &
//                     FileAttributes.ReparsePoint) != 0)
//                 {
//                     return NotFound();
//                 }
//             }

//             // Only allow HTML files
//             var extension = Path.GetExtension(filePath);

//             if (!extension.Equals(
//                     ".html",
//                     StringComparison.OrdinalIgnoreCase) &&
//                 !extension.Equals(
//                     ".htm",
//                     StringComparison.OrdinalIgnoreCase))
//             {
//                 return NotFound();
//             }

//             if (!System.IO.File.Exists(filePath))
//             {
//                 return NotFound();
//             }

//             // Read HTML content
//             var html = await System.IO.File.ReadAllTextAsync(
//                 filePath,
//                 cancellationToken
//             );

//             // Build base URL
//             var directoryUrl = string.Join(
//                 "/",
//                 segments.SkipLast(1).Select(Uri.EscapeDataString)
//             );

//             var baseUrl = $"{Request.PathBase}/Files/";

//             if (!string.IsNullOrEmpty(directoryUrl))
//             {
//                 baseUrl += directoryUrl + "/";
//             }

//             var baseTag =
//                 $"<base href=\"{HtmlEncoder.Default.Encode(baseUrl)}\">";

//             // Remove existing base tags
//             html = Regex.Replace(
//                 html,
//                 @"<base\b[^>]*>",
//                 "",
//                 RegexOptions.IgnoreCase
//             );

//             // Insert base tag
//             var headRegex = new Regex(
//                 @"<head\b[^>]*>",
//                 RegexOptions.IgnoreCase
//             );

//             if (headRegex.IsMatch(html))
//             {
//                 html = headRegex.Replace(
//                     html,
//                     match => match.Value +
//                         Environment.NewLine + baseTag,
//                     1
//                 );
//             }
//             else
//             {
//                 html = $"<head>{baseTag}</head>{html}";
//             }

//             return Content(html, "text/html; charset=utf-8");
//         }
//         catch (OperationCanceledException)
//         {
//             throw;
//         }
//         catch (Exception)
//         {
//             return NotFound();
//         }
//     }
// }