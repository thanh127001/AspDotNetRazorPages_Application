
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
    private readonly IAppCoreService _core;
    private readonly IAppRuntimeService _runtime;
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(
        IAppCoreService core,
        IAppRuntimeService runtime,
        AppDbContext db,
        IConfiguration configuration,
        ILogger<LoginModel> logger)
    {
        _core = core;
        _runtime = runtime;
        _db = db;
        _configuration = configuration;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [BindProperty]
    public string PasscodeInput { get; set; } = string.Empty;

    [BindProperty]
    public string? GateToken { get; set; }

    [BindProperty]
    public LoginInput Login { get; set; } = new();

    // Chuyển GUID qua redirect sau khi Passcode đúng.
    [TempData]
    public string? PendingGateToken { get; set; }

    public bool IsGatePassed =>
        _runtime.ValidateLoginGateToken(GateToken);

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

        GateToken = PendingGateToken;
        PendingGateToken = null;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("./Index");

        Response.Headers.CacheControl = "no-store";

        // BƯỚC 1: Chưa có GUID => kiểm tra Passcode.
        if (string.IsNullOrWhiteSpace(GateToken))
        {
            var configuredPasscode =
                _configuration["LoginGate:Passcode"];

            if (string.IsNullOrWhiteSpace(configuredPasscode))
            {
                _logger.LogError(
                    "LoginGate:Passcode is not configured. Login is blocked.");

                SendMessages(new List<string>
                {
                    await _core.GetResourceValueAsync(
                        "LoginGate.NotConfigured")
                }, "danger");

                return Page();
            }

            if (!PasscodeMatches(
                PasscodeInput,
                configuredPasscode))
            {
                PasscodeInput = string.Empty;

                SendMessages(new List<string>
                {
                    await _core.GetResourceValueAsync(
                        "LoginGate.InvalidPasscode")
                }, "danger");

                return Page();
            }

            // Passcode đúng: sinh GUID lưu trong AppRuntimeService.
            PendingGateToken = _runtime.CreateLoginGateToken();

            PasscodeInput = string.Empty;

            // Redirect về URL sạch, không có ?handler.
            return RedirectToPage("./Login", new
            {
                ReturnUrl
            });
        }

        // BƯỚC 2: Có GUID => kiểm tra GUID.
        if (!_runtime.ValidateLoginGateToken(GateToken))
        {
            GateToken = null;
            Login = new LoginInput();

            SendMessages(new List<string>
            {
                await _core.GetResourceValueAsync(
                    "LoginGate.GateRequired")
            }, "danger");

            return Page();
        }

        // BƯỚC 3: GUID hợp lệ => kiểm tra tài khoản.
        if (string.IsNullOrWhiteSpace(Login.Username) ||
            string.IsNullOrEmpty(Login.Password))
        {
            SendMessages(new List<string>
            {
                "CredentialsRequired"
            }, "danger");

            return Page();
        }

        var username = Login.Username.Trim();

        var entity = await _db.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Username == username && x.Status == 1,
                cancellationToken);

        if (entity is null || entity.Password != Login.Password)
        {
            // Giữ GUID để người dùng thử lại trong 5 phút.
            SendMessages(new List<string>
            {
                "InvalidCredentials"
            }, "danger");

            return Page();
        }

        // Đăng nhập thành công.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, entity.Id),
            new(ClaimTypes.Name, entity.Username),
            new(ClaimTypes.Role, entity.Role.ToString())
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        // Thu hồi GUID sau khi đăng nhập thành công.
        _runtime.RevokeLoginGateToken(GateToken);

        return !string.IsNullOrWhiteSpace(ReturnUrl) &&
               Url.IsLocalUrl(ReturnUrl)
            ? LocalRedirect(ReturnUrl)
            : RedirectToPage("./Index");
    }

    private static bool PasscodeMatches(
        string supplied,
        string expected)
    {
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied.Trim());
        var expectedBytes = Encoding.UTF8.GetBytes(expected);

        return suppliedBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(
                   suppliedBytes,
                   expectedBytes);
    }
}
