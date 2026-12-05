using System.ComponentModel.DataAnnotations;
using Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Application.Pages;

public class InitializationModel : PageModel
{
    private readonly IAppRuntimeService _runtime;
    private readonly IAppDatabaseService _database;

    public InitializationModel(
        IAppRuntimeService runtime,
        IAppDatabaseService database)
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

    private const string _lockoutMessage = "The application could not be started.";


    public IActionResult OnGet()
    {
        if (_runtime.IsUnlocked)
        {
            return RedirectToPage("/Index");
        }

        if (_runtime.IsLocked)
        {
            ErrorMessage = _lockoutMessage;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (_runtime.IsLocked)
        {
            ErrorMessage = _lockoutMessage;
            return Page();
        }

        if (!ModelState.IsValid)
        {
            ErrorMessage = "Please enter the access code.";
            return Page();
        }

        try
        {
            var unlocked = await _database.TryUnlockAsync(AccessCode);

            if (!unlocked)
            {
                _runtime.RegisterFailedAttempt();

                ErrorMessage = _runtime.IsLocked
                    ? _lockoutMessage
                    : $"Invalid Access code. {_runtime.FailedAttempts}/3 attempts used.";

                return Page();
            }

            return RedirectToPage("/Index");
        }
        catch
        {
            ErrorMessage = _lockoutMessage;
            return Page();
        }
    }
}
