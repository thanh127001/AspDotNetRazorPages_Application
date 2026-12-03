using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Application.Pages;

public abstract class AppPageModel : PageModel
{
    protected string ResolveCulture()
    {
        var feature = HttpContext.Features
            .Get<IRequestCultureFeature>();

        var culture = CultureInfo.CurrentUICulture.Name;

        if (feature?.Provider is QueryStringRequestCultureProvider)
        {
            var cookieName = CookieRequestCultureProvider.DefaultCookieName;

            var cookieValue = CookieRequestCultureProvider.MakeCookieValue(
                feature.RequestCulture);

            if (Request.Cookies[cookieName] != cookieValue)
            {
                Response.Cookies.Append(
                    cookieName,
                    cookieValue,
                    new CookieOptions
                    {
                        Expires = DateTimeOffset.UtcNow.AddYears(1),
                        HttpOnly = true,
                        Secure = Request.IsHttps,
                        SameSite = SameSiteMode.Lax,
                        Path = "/",
                        IsEssential = true
                    });
            }
        }

        return culture;
    }

    public void SetTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            ViewData.Remove("Title");
            return;
        }

        ViewData["Title"] = title.Trim();
    }

    protected void SendMessages(List<string> messages, string messageType)
    {
        var filteredMessages = messages.Where(message => !string.IsNullOrWhiteSpace(message)).ToList();
        if (filteredMessages.Count == 0)
        {
            return;
        }

        var type = messageType?.Trim().ToLowerInvariant();
        if (type is not ("success" or "info" or "warning" or "danger"))
        {
            type = "info";
        }

        TempData["Messages"] = JsonSerializer.Serialize(new { type, messages = filteredMessages });
    }
}