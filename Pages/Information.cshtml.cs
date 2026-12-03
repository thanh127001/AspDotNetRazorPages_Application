using Application.Models;
using Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Application.Pages;

public class InformationModel : AppPageModel
{
    [BindProperty(SupportsGet = true)]
    public string Code { get; set; } = string.Empty;
    
    public IActionResult OnGet()
    {
        ResolveCulture();
        
        switch (Code?.ToLowerInvariant())
        {
            case "about":
            case "contact":
            case "privacy":
            case "terms":
                return Page();

            default: return NotFound();
        }
    }
}
