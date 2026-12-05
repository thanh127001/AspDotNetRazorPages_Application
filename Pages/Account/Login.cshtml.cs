using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Application.Data;
using Application.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Application.Pages.Account;

public class LoginModel : AppPageModel
{
    private const string GatePassedKey = "LoginGate.Passed";
    private const string FailedAttemptsKey = "LoginGate.FailedAttempts";
    private const string LockoutEndKey = "LoginGate.LockoutEnd";
    private const int MaximumFailedAttempts = 3;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(30);

    private readonly IAppCoreService _core;
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(IAppCoreService core, AppDbContext db, IConfiguration configuration, ILogger<LoginModel> logger)
    {
        _core = core;
        _db = db;
        _configuration = configuration;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [BindProperty]
    public string PasscodeInput { get; set; } = string.Empty;

    [BindProperty]
    public LoginInput Login { get; set; } = new();

    public bool IsGatePassed =>
        HttpContext.Session.GetString(GatePassedKey) == "1" && !IsLocked;

    public bool IsLocked
    {
        get
        {
            var value = HttpContext.Session.GetString(LockoutEndKey);
            if (!long.TryParse(value, out var unixSeconds))
                return false;

            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() < unixSeconds)
                return true;

            HttpContext.Session.Remove(LockoutEndKey);
            HttpContext.Session.Remove(FailedAttemptsKey);
            HttpContext.Session.Remove(GatePassedKey);
            return false;
        }
    }

    public string LockoutRemainingText
    {
        get
        {
            var value = HttpContext.Session.GetString(LockoutEndKey);
            if (!long.TryParse(value, out var unixSeconds))
                return string.Empty;

            var remaining = DateTimeOffset.FromUnixTimeSeconds(unixSeconds) - DateTimeOffset.UtcNow;
            if (remaining < TimeSpan.Zero)
                remaining = TimeSpan.Zero;

            return $"{(int)remaining.TotalMinutes:D2}:{remaining.Seconds:D2}";
        }
    }

    public sealed class LoginInput
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("./Index");

        Response.Headers.CacheControl = "no-store";
        return Page();
    }

    public async Task<IActionResult> OnPostPasscodeAsync()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("./Index");

        if (IsLocked)
            return Page();

        var configuredPasscode = _configuration["LoginGate:Passcode"];
        if (string.IsNullOrWhiteSpace(configuredPasscode))
        {
            _logger.LogError("LoginGate:Passcode is not configured. Login is blocked.");
            SendMessages(new List<string>
            {
                await _core.GetResourceValueAsync("LoginGate.NotConfigured")
            }, "danger");
            return Page();
        }

        if (!PasscodeMatches(PasscodeInput, configuredPasscode))
        {
            RegisterFailedAttempt();
            var messageCode = IsLocked ? "LoginGate.Locked" : "LoginGate.InvalidPasscode";
            SendMessages(new List<string>
            {
                await _core.GetResourceValueAsync(messageCode)
            }, "danger");
            return Page();
        }

        HttpContext.Session.Remove(FailedAttemptsKey);
        HttpContext.Session.Remove(LockoutEndKey);
        HttpContext.Session.SetString(GatePassedKey, "1");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("./Index");

        if (IsLocked)
            return Page();

        if (!IsGatePassed)
        {
            SendMessages(new List<string>
            {
                await _core.GetResourceValueAsync("LoginGate.GateRequired")
            }, "danger");
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Login.Username) || string.IsNullOrEmpty(Login.Password))
        {
            SendMessages(new List<string> { "CredentialsRequired" }, "danger");
            return Page();
        }

        var username = Login.Username.Trim();
        var entity = await _db.AppUsers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Username == username && x.Status == 1, cancellationToken);

        if (entity is null || entity.Password != Login.Password)
        {
            RegisterFailedAttempt();
            var message = IsLocked
                ? await _core.GetResourceValueAsync("LoginGate.Locked")
                : "InvalidCredentials";
            SendMessages(new List<string> { message }, "danger");
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, entity.Id),
            new(ClaimTypes.Name, entity.Username),
            new(ClaimTypes.Role, entity.Role.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return !string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl)
            ? LocalRedirect(ReturnUrl)
            : RedirectToPage("./Index");
    }

    private void RegisterFailedAttempt()
    {
        var attempts = (HttpContext.Session.GetInt32(FailedAttemptsKey) ?? 0) + 1;

        if (attempts >= MaximumFailedAttempts)
        {
            var end = DateTimeOffset.UtcNow.Add(LockoutDuration).ToUnixTimeSeconds();
            HttpContext.Session.SetString(LockoutEndKey, end.ToString());
            HttpContext.Session.Remove(GatePassedKey);
            HttpContext.Session.Remove(FailedAttemptsKey);
            return;
        }

        HttpContext.Session.SetInt32(FailedAttemptsKey, attempts);
    }

    private static bool PasscodeMatches(string supplied, string expected)
    {
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied.Trim());
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        return suppliedBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
    }
}
