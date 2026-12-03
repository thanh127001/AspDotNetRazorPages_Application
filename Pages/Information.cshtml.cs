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

    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    
    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        ResolveCulture();
        
        if (!new[] { "about", "contact", "privacy", "terms" }.Contains(Code?.ToLowerInvariant()))
        {
            return NotFound();
        }

        string resTitle = await _appCoreService.GetResourceValueAsync($"{Code}.title");
        this.Title = resTitle;
        
        string resBody = await _appCoreService.GetResourceValueAsync($"{Code}.body");
        this.Body = resBody;

        return Page();
    }
}
