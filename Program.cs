using Application.Data;
using Application.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Localization;

// Initialize SQLCipher
SQLitePCL.Batteries_V2.Init();

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddRazorPages(options =>
{
    // Chỉ cần đăng nhập
    options.Conventions.AuthorizeFolder("/Account", "AuthenticatedOnly");

    // Không cần đăng nhập
    options.Conventions.AllowAnonymousToPage("/Index");
    options.Conventions.AllowAnonymousToPage("/Information");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToPage("/StaticContent");
    options.Conventions.AllowAnonymousToPage("/Initiation");
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/SetCulture");

    // Các Page và Folder còn lại mặc định AdministratorOnly
});

// AddAuthorization đăng ký policy AdministratorOnly.
// RequireAuthenticatedUser yêu cầu đăng nhập; RequireRole("1") yêu cầu Role bằng "1".
builder.Services.AddAuthorization(options =>
{
    // Chỉ Administrator
    options.AddPolicy("AdministratorOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Administrator");
    });

    // Chỉ cần đăng nhập
    options.AddPolicy("AuthenticatedOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
    });

    // Mặc định chỉ Administrator
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole("1")
        .Build();
});

// AddAuthentication chọn CookieAuthenticationDefaults.AuthenticationScheme để xác thực.
// AddCookie cấu hình LoginPath cho trường hợp chưa đăng nhập và AccessDeniedPath khi thiếu quyền.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Error";
        // OnRedirectToAccessDenied chuyển yêu cầu thiếu quyền đến /Error với statusCode=403.
        options.Events.OnRedirectToAccessDenied = context =>
        {
            // context.Request.PathBase giữ đúng đường dẫn khi ứng dụng chạy trong thư mục con.
            context.Response.Redirect($"{context.Request.PathBase}/Error?statusCode=403");
            return Task.CompletedTask;
        };
        // HttpOnly ngăn JavaScript đọc Cookie; SecurePolicy.Always chỉ gửi Cookie qua HTTPS.
        // SameSiteMode.Lax hạn chế gửi Cookie trong một số yêu cầu từ trang khác.
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        // ExpireTimeSpan đặt thời hạn 24 giờ; SlidingExpiration cho phép gia hạn khi hoạt động.
        options.ExpireTimeSpan = TimeSpan.FromHours(24);
        options.SlidingExpiration = true;
    });

// Database directory
var dataDirectory = Path.Combine(
    builder.Environment.ContentRootPath,
    "AppData"
);

Directory.CreateDirectory(dataDirectory);

// Database path
var databasePath = Path.Combine(
    dataDirectory,
    "Application.db"
);

// Database password
var accessCode = builder.Configuration["AccessCode"];

if (string.IsNullOrWhiteSpace(accessCode))
{
    throw new InvalidOperationException(
        "AccessCode is not configured."
    );
}

// SQLCipher connection string
var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = databasePath,
    Password = accessCode
}.ToString();

// Register services
builder.Services.AddScoped<IAppCoreService, AppCoreService>();
builder.Services.AddScoped<IAppInitiationService, AppInitiationService>();
builder.Services.AddSingleton<IAppRuntimeService, AppRuntimeService>();
builder.Services.AddScoped<Application.Services.AppFileService>();
builder.Services.AddLocalization();
builder.Services.AddScoped<IAppResourceService, AppResourceService>();
builder.Services.AddScoped<AppStringLocalizer>();
builder.Services.AddScoped<IStringLocalizer>(sp => sp.GetRequiredService<AppStringLocalizer>());

// Configure Localization
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = new[] { "en", "vi", "zh" };

    options.SetDefaultCulture("en")
        .AddSupportedCultures(cultures)
        .AddSupportedUICultures(cultures);

    options.RequestCultureProviders.Clear();

    options.RequestCultureProviders.Add(
        new CookieRequestCultureProvider());
});

// Register DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString)
);

var app = builder.Build();

var filesPath = Path.Combine(
    app.Environment.ContentRootPath,
    "AppData",
    "Files"
);

Directory.CreateDirectory(filesPath);

var contentTypeProvider = new FileExtensionContentTypeProvider();

// Disable direct access to HTML files
contentTypeProvider.Mappings.Remove(".html");
contentTypeProvider.Mappings.Remove(".htm");

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(filesPath),
    RequestPath = "/Files",
    ContentTypeProvider = contentTypeProvider,
    ServeUnknownFileTypes = false
});

// Initialize and migrate database
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    db.Database.OpenConnection();

    try
    {
        // Verify SQLCipher
        using (var command = db.Database
            .GetDbConnection()
            .CreateCommand())
        {
            command.CommandText = "PRAGMA cipher_version;";

            var cipherVersion = command.ExecuteScalar();

            if (cipherVersion == null ||
                string.IsNullOrWhiteSpace(cipherVersion.ToString()))
            {
                throw new InvalidOperationException(
                    "SQLCipher is not available."
                );
            }
        }

        // Apply pending migrations
        db.Database.Migrate();

        // Initialize application data
        var initiation = scope.ServiceProvider
            .GetRequiredService<IAppInitiationService>();

        var initiated = await initiation.InitiateAsync();

        if (!initiated)
        {
            throw new InvalidOperationException(
                "Application initiation failed."
            );
        }
    }
    finally
    {
        db.Database.CloseConnection();
    }
}

// Initialize runtime cache
var runtime = app.Services.GetRequiredService<IAppRuntimeService>();
var cached = await runtime.CacheAllAsync();
if (!cached)
{
    throw new InvalidOperationException("Application runtime cache failed.");
}

// Configure HTTP pipeline
// if (!app.Environment.IsDevelopment())
// {
//     app.UseExceptionHandler("/Error");
//     app.UseHsts();
// }

app.UseExceptionHandler("/Error");

app.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}");

app.UseHttpsRedirection();

// Localization
app.UseRequestLocalization();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
