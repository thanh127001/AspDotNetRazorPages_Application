using Application.Models;
using Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Application.Pages;

public class InformationModel : AppPageModel
{
    private readonly IAppCoreService _appCoreService;
    public InformationModel(IAppCoreService appCoreService)
    {
        _appCoreService = appCoreService;
    }

    [BindProperty(SupportsGet = true)]
    public string Code { get; set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    
    
    public async Task<IActionResult> OnGetAsync()
    {
        ResolveCulture();
        
        // switch (Code?.ToLowerInvariant())
        // {
        //     case "about":
        //     case "contact":
        //     case "privacy":
        //     case "terms":
        //         return Page();

        //     default: return NotFound();
        // }

        // kiểm tra nếu code  thuộc danh sách các code hợp lệ thì trả về Page, ngược lại trả về NotFound. không phân biệt chữ hoa chữ thường
        var validCodes = new List<string> { "about", "contact", "privacy", "terms" };
        if (validCodes.Contains(Code.ToLowerInvariant()))
        {
            var valueResult = await _appCoreService.GetResourceValueAsync(new List<string> { $"{Code}.Title", $"{Code}.Body" });
            Title = valueResult[$"{Code}.Title"];
            Body = valueResult[$"{Code}.Body"];
            return Page();
        }
        else
        {
            return NotFound();
        }
    }
}
