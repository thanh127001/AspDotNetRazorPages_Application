using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Application.Data;
using Application.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Application.Pages.Account;

public class LoginModel : AppPageModel
{
    private static readonly TimeSpan GateTokenLifetime = TimeSpan.FromMinutes(10);

    private readonly IAppCoreService _core;
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginModel> _logger;
    private readonly IDataProtector _gateProtector;

    public LoginModel(
        IAppCoreService core,
        AppDbContext db,
        IConfiguration configuration,
        ILogger<LoginModel> logger,
        IDataProtectionProvider dataProtectionProvider)
    {
        _core = core;
        _db = db;
        _configuration = configuration;
        _logger = logger;
        _gateProtector = dataProtectionProvider.CreateProtector("Application.Account.Login.PasscodeGate.v1");
    }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [BindProperty]
    public string PasscodeInput { get; set; } = string.Empty;

    [BindProperty]
    public string? GateToken { get; set; }

    [BindProperty]
    public LoginInput Login { get; set; } = new();

    public bool IsGatePassed => IsValidGateToken(GateToken);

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

        Response.Headers.CacheControl = "no-store";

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
            SendMessages(new List<string>
            {
                await _core.GetResourceValueAsync("LoginGate.InvalidPasscode")
            }, "danger");
            return Page();
        }

        var issuedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        GateToken = _gateProtector.Protect(issuedAt);
        PasscodeInput = string.Empty;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("./Index");

        Response.Headers.CacheControl = "no-store";

        if (!IsGatePassed)
        {
            GateToken = null;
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
            SendMessages(new List<string> { "InvalidCredentials" }, "danger");
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, entity.Id),
            new(ClaimTypes.Name, entity.Username),
            new(ClaimTypes.Role, entity.Role.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return !string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl)
            ? LocalRedirect(ReturnUrl)
            : RedirectToPage("./Index");
    }

    private bool IsValidGateToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            var issuedAtText = _gateProtector.Unprotect(token);
            if (!long.TryParse(issuedAtText, out var issuedAt))
                return false;

            var age = DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeSeconds(issuedAt);
            return age >= TimeSpan.Zero && age <= GateTokenLifetime;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool PasscodeMatches(string supplied, string expected)
    {
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied.Trim());
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        return suppliedBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
    }
}