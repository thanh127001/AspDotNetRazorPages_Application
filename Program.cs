using Application.Data;
using Application.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

// Initialize SQLCipher.
SQLitePCL.Batteries_V2.Init();

var builder = WebApplication.CreateBuilder(args);

// Add services.

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.Name = ".Application.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

builder.Services.AddRazorPages(options =>
{
    // Mặc định: tất cả các trang đều yêu cầu đăng nhập.
    options.Conventions.AuthorizeFolder("/", "AuthenticatedOnly");

    // Các trang cho phép truy cập không cần đăng nhập.
    options.Conventions.AllowAnonymousToPage("/Index");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToPage("/Information");
    options.Conventions.AllowAnonymousToPage("/SetCulture");
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/StaticContent");
    options.Conventions.AllowAnonymousToPage("/Initialization");

    // Các page/folder chỉ dành cho Administrator (Role = 1).
    options.Conventions.AuthorizePage("/Administration", "AdministratorOnly");
    options.Conventions.AuthorizeFolder("/User", "AdministratorOnly");
    options.Conventions.AuthorizeFolder("/File", "AdministratorOnly");
    options.Conventions.AuthorizeFolder("/Resource", "AdministratorOnly");
});

builder.Services.AddAuthorization(options =>
{
    // Yêu cầu người dùng đã đăng nhập.
    options.AddPolicy("AuthenticatedOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
    });

    // Yêu cầu đăng nhập và có Role = 1.
    options.AddPolicy("AdministratorOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("1");
    });
});


builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Error";

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.Redirect(
                $"{context.Request.PathBase}/Error?statusCode=403");
            return Task.CompletedTask;
        };

        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(24);
        options.SlidingExpiration = true;
    });

// Database location.
var dataDirectory = Path.Combine(
    builder.Environment.ContentRootPath,
    "AppData");

Directory.CreateDirectory(dataDirectory);

var databasePath = Path.Combine(dataDirectory, "Application.db");

// Runtime state stores the AccessCode in memory.
builder.Services.AddSingleton<IAppRuntimeService, AppRuntimeService>();
builder.Services.AddSingleton<IAppDatabaseService, AppDatabaseService>();

builder.Services.AddScoped<IAppCoreService, AppCoreService>();
builder.Services.AddScoped<IAppInitiationService, AppInitiationService>();
builder.Services.AddScoped<IAppFileService, AppFileService>();

builder.Services.AddLocalization();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = new[] { "en", "vi", "zh" };

    options.SetDefaultCulture("en")
        .AddSupportedCultures(cultures)
        .AddSupportedUICultures(cultures);

    options.RequestCultureProviders.Clear();
    options.RequestCultureProviders.Add(
        new QueryStringRequestCultureProvider());
    options.RequestCultureProviders.Add(
        new CookieRequestCultureProvider());
});

// Resolve the AccessCode from AppRuntimeService when a DbContext is requested.
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var runtime = serviceProvider.GetRequiredService<IAppRuntimeService>();

    if (!runtime.IsUnlocked || string.IsNullOrWhiteSpace(runtime.AccessCode))
    {
        throw new InvalidOperationException(
            "Database is locked. Enter the AccessCode first.");
    }

    var connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        Password = runtime.AccessCode
    }.ToString();

    options.UseSqlite(connectionString);
});

var app = builder.Build();

var filesPath = Path.Combine(
    app.Environment.ContentRootPath,
    "AppData",
    "Files");

Directory.CreateDirectory(filesPath);

var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings.Remove(".html");
contentTypeProvider.Mappings.Remove(".htm");

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(filesPath),
    RequestPath = "/Files",
    ContentTypeProvider = contentTypeProvider,
    ServeUnknownFileTypes = false
});

// If AccessCode is configured, try to unlock and initialize automatically.
// If it is missing or invalid, the application remains available at /Initialization.
var runtime = app.Services.GetRequiredService<IAppRuntimeService>();
var configuredAccessCode = builder.Configuration["AccessCode"];

if (!string.IsNullOrWhiteSpace(configuredAccessCode))
{
    var databaseService = app.Services.GetRequiredService<IAppDatabaseService>();

    try
    {
        var unlocked = await databaseService.TryUnlockAsync(configuredAccessCode);

        if (!unlocked)
        {
            runtime.ClearAccessCode();
            app.Logger.LogWarning(
                "The configured AccessCode is invalid. Waiting for manual unlock.");
        }
    }
    catch (Exception ex)
    {
        runtime.ClearAccessCode();
        app.Logger.LogError(
            ex,
            "Automatic database unlock failed. Waiting for manual unlock.");
    }
}

// Configure HTTP pipeline.
app.UseExceptionHandler("/Error");
app.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}");

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();
app.UseSession();

// Do not allow application pages to run before the database is unlocked.
app.Use(async (context, next) =>
{
    if (!runtime.IsUnlocked &&
        !string.Equals(context.Request.Path.Value, "/Initialization", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect(
            $"{context.Request.PathBase}/Initialization");
        return;
    }

    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages().WithStaticAssets();

app.Run();