using System.ComponentModel.DataAnnotations;
using Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Application.Pages;

public class UnlockModel : PageModel
{
    private readonly IAppRuntimeService _runtime;
    private readonly AppDatabaseService _database;

    public UnlockModel(
        IAppRuntimeService runtime,
        AppDatabaseService database)
    {
        _runtime = runtime;
        _database = database;
    }

    [BindProperty]
    [Required]
    [DataType(DataType.Password)]
    public string AccessCode { get; set; } = string.Empty;

    public string? ErrorMessage { get; private set; }

    public bool IsLocked => _runtime.IsLocked;

    public IActionResult OnGet()
    {
        if (_runtime.IsUnlocked)
        {
            return RedirectToPage("/Index");
        }

        if (_runtime.IsLocked)
        {
            ErrorMessage = "Access is locked after 3 failed attempts. Restart the application to try again.";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (_runtime.IsLocked)
        {
            ErrorMessage = "Access is locked after 3 failed attempts. Restart the application to try again.";
            return Page();
        }

        if (!ModelState.IsValid)
        {
            ErrorMessage = "Please enter the AccessCode.";
            return Page();
        }

        try
        {
            var unlocked = await _database.TryUnlockAsync(AccessCode);

            if (!unlocked)
            {
                _runtime.RegisterFailedAttempt();

                ErrorMessage = _runtime.IsLocked
                    ? "Access is locked after 3 failed attempts. Restart the application to try again."
                    : $"Invalid AccessCode. {_runtime.FailedAttempts}/3 attempts used.";

                return Page();
            }

            return RedirectToPage("/Index");
        }
        catch
        {
            ErrorMessage = "The database could not be initialized. Check the application logs.";
            return Page();
        }
    }
}
