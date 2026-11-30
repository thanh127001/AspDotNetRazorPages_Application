using Application.Models;
using Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Application.Pages.User;

public class CreateModel : AppPageModel
{
    private readonly IAppCoreService _appCoreService;

    public CreateModel(IAppCoreService appCoreService)
    {
        _appCoreService = appCoreService;
    }

    [BindProperty]
    public AppUserModel UserToCreate { get; set; } = new();

    public IActionResult OnGet()
    {
        UserToCreate = new AppUserModel() { Role = 0, Status = 0 };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await _appCoreService.CreateUserAsync(UserToCreate, cancellationToken);
        SendMessages(result.Messages, result.Success ? "success" : "danger");
        if (result.Success)
        {
            return RedirectToPage("Details", new { id = result.Data });
        }
        return Page();
    }
}
