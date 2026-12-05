using Application.Common;
using Application.Data;
using Application.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;

namespace Application.Services;

public class AppCoreService : IAppCoreService
{
    private readonly AppDbContext _db;
    private readonly ILogger<AppCoreService> _logger;
    private readonly CultureInfo _defaultCulture;

    public AppCoreService(
        AppDbContext db,
        ILogger<AppCoreService> logger,
        IOptions<RequestLocalizationOptions> options)
    {
        _db = db;
        _logger = logger;
        _defaultCulture = options.Value.DefaultRequestCulture.UICulture;
    }

    #region Users
    public async Task<AppResultModel<List<AppUserModel>>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var models = await _db.AppUsers.AsNoTracking().OrderBy(x => x.Username)
            .Select(x => new AppUserModel
            {
                Id = x.Id,
                Username = x.Username,
                Status = x.Status,
                Role = x.Role
            }).ToListAsync(cancellationToken);

            return AppResultModel<List<AppUserModel>>.Ok(models);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<List<AppUserModel>>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<AppUserModel?>> GetUserAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            var model = await _db.AppUsers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new AppUserModel
            {
                Id = x.Id,
                Username = x.Username,
                Status = x.Status,
                Role = x.Role
            }).FirstOrDefaultAsync(cancellationToken);

            if (model == null)
            {
                return AppResultModel<AppUserModel?>.Fail("Data not found.");
            }

            return AppResultModel<AppUserModel?>.Ok(model);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<AppUserModel?>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<AppUserModel?>> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        try
        {
            var model = await _db.AppUsers.AsNoTracking()
            .Where(x => x.Username == username)
            .Select(x => new AppUserModel
            {
                Id = x.Id,
                Username = x.Username,
                Status = x.Status,
                Role = x.Role
            }).FirstOrDefaultAsync(cancellationToken);

            if (model == null)
            {
                return AppResultModel<AppUserModel?>.Fail("Data not found.");
            }

            return AppResultModel<AppUserModel?>.Ok(model);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<AppUserModel?>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<string>> CreateUserAsync(
    AppUserModel input,
    CancellationToken cancellationToken = default)
    {
        try
        {
            if (input == null)
            {
                return AppResultModel<string>.Fail("Input cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(input.Username))
            {
                return AppResultModel<string>.Fail("Username is required.");
            }

            if (string.IsNullOrWhiteSpace(input.Password))
            {
                return AppResultModel<string>.Fail("Password is required.");
            }

            if (input.Status is not (0 or 1))
            {
                return AppResultModel<string>.Fail("Invalid status.");
            }

            if (input.Role is not (0 or 1))
            {
                return AppResultModel<string>.Fail("Invalid role.");
            }

            input.Username = input.Username.Trim();

            bool usernameExists = await _db.AppUsers.AnyAsync(
                x => x.Username == input.Username,
                cancellationToken);

            if (usernameExists)
            {
                return AppResultModel<string>.Fail("Username already exists.");
            }

            // Validate administrator status.
            if (input.Role == 1 && input.Status != 1)
            {
                return AppResultModel<string>.Fail("The administrator must be active.");
            }

            // Ensure only one administrator exists.
            if (input.Role == 1)
            {
                bool existingAdmin = await _db.AppUsers.AnyAsync(
                    x => x.Role == 1,
                    cancellationToken);

                if (existingAdmin)
                {
                    return AppResultModel<string>.Fail("Administrator already exists.");
                }
            }

            var entity = new AppUser
            {
                Id = AppIdGenerator.GenerateId(),
                Username = input.Username,
                Password = input.Password,
                Status = input.Status,
                Role = input.Role
            };

            _db.AppUsers.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);

            return AppResultModel<string>.Ok(entity.Id);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<string>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<bool>> UpdateUserAsync(AppUserModel input, CancellationToken cancellationToken = default)
    {
        try
        {
            if (input == null)
            {
                return AppResultModel<bool>.Fail("Input cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(input.Id))
            {
                return AppResultModel<bool>.Fail("Id is required.");
            }

            if (string.IsNullOrWhiteSpace(input.Username))
            {
                return AppResultModel<bool>.Fail("Username is required.");
            }

            if (input.Status is not (0 or 1))
            {
                return AppResultModel<bool>.Fail("Invalid status.");
            }

            if (input.Role is not (0 or 1))
            {
                return AppResultModel<bool>.Fail("Invalid role.");
            }

            input.Username = input.Username.Trim();

            var entity = await _db.AppUsers.FirstOrDefaultAsync(
                x => x.Id == input.Id,
                cancellationToken);

            if (entity == null)
            {
                return AppResultModel<bool>.Fail("Data not found.");
            }

            bool usernameExists = await _db.AppUsers.AnyAsync(
                x => x.Username == input.Username && x.Id != entity.Id,
                cancellationToken);

            if (usernameExists)
            {
                return AppResultModel<bool>.Fail("Username already exists.");
            }

            // Prevent changing the existing administrator's username.
            if (entity.Role == 1 &&
                !string.Equals(input.Username, entity.Username, StringComparison.Ordinal))
            {
                return AppResultModel<bool>.Fail(
                    "The administrator's username cannot be changed.");
            }

            // Prevent changing the existing administrator's role.
            if (entity.Role == 1 && input.Role != 1)
            {
                return AppResultModel<bool>.Fail(
                    "The administrator's role cannot be changed.");
            }

            // Validate administrator status.
            if (input.Role == 1 && input.Status != 1)
            {
                return AppResultModel<bool>.Fail(
                    "The administrator must be active.");
            }

            // Ensure only one administrator exists.
            if (input.Role == 1)
            {
                bool existingAdmin = await _db.AppUsers.AnyAsync(
                    x => x.Role == 1 && x.Id != entity.Id,
                    cancellationToken);

                if (existingAdmin)
                {
                    return AppResultModel<bool>.Fail(
                        "Administrator already exists.");
                }
            }

            entity.Username = input.Username;
            entity.Status = input.Status;
            entity.Role = input.Role;

            if (!string.IsNullOrWhiteSpace(input.Password))
            {
                entity.Password = input.Password;
            }

            await _db.SaveChangesAsync(cancellationToken);

            return AppResultModel<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<bool>.Fail($"[{errorCode}] {errorMessage}");
        }
    }


    public async Task<AppResultModel<bool>> DeleteUserAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            var entity = await _db.AppUsers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entity == null)
            {
                return AppResultModel<bool>.Fail("Data not found.");
            }

            if (entity.Role == 1)
            {
                return AppResultModel<bool>.Fail("Cannot delete a protected user.");
            }

            _db.AppUsers.Remove(entity);
            await _db.SaveChangesAsync(cancellationToken);

            return AppResultModel<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<bool>.Fail($"[{errorCode}] {errorMessage}");
        }
    }
    #endregion

    #region Resources
    public async Task<AppResultModel<List<AppResourceModel>>> GetResourcesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var models = await _db.AppResources.AsNoTracking()
            .OrderBy(x => x.Code)
            .ThenBy(x => x.Culture)
            .Select(x => new AppResourceModel
            {
                Id = x.Id,
                Code = x.Code,
                Culture = x.Culture,
                Value = x.Value,
                Protected = x.Protected
            }).ToListAsync(cancellationToken);

            return AppResultModel<List<AppResourceModel>>.Ok(models);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<List<AppResourceModel>>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<List<AppResourceModel>>> GetResourcesAsync(string pattern, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                return AppResultModel<List<AppResourceModel>>.Fail(
                    "Pattern is required.");
            }

            pattern = pattern.Trim();
            var prefix = pattern + ".";

            var models = await _db.AppResources
                .AsNoTracking()
                .Where(x => x.Code == pattern || x.Code.StartsWith(prefix))
                .OrderBy(x => x.Code)
                .Select(x => new AppResourceModel
                {
                    Id = x.Id,
                    Code = x.Code,
                    Culture = x.Culture,
                    Value = x.Value
                })
                .ToListAsync(cancellationToken);

            return AppResultModel<List<AppResourceModel>>.Ok(models);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";

            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");

            return AppResultModel<List<AppResourceModel>>.Fail(
                $"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<AppResourceModel?>> GetResourceAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            var model = await _db.AppResources.AsNoTracking().Select(x => new AppResourceModel
            {
                Id = x.Id,
                Code = x.Code,
                Culture = x.Culture,
                Value = x.Value,
                Protected = x.Protected
            }).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (model == null)
            {
                return AppResultModel<AppResourceModel?>.Fail("Data not found.");
            }

            return AppResultModel<AppResourceModel?>.Ok(model);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<AppResourceModel?>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<string>> CreateResourceAsync(AppResourceModel input, CancellationToken cancellationToken = default)
    {
        try
        {
            if (input == null)
            {
                return AppResultModel<string>.Fail("Input cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(input.Code))
            {
                return AppResultModel<string>.Fail("Code is required.");
            }

            if (string.IsNullOrWhiteSpace(input.Culture))
            {
                return AppResultModel<string>.Fail("Culture is required.");
            }

            if (string.IsNullOrWhiteSpace(input.Value))
            {
                return AppResultModel<string>.Fail("Value is required.");
            }

            input.Code = input.Code.Trim();
            input.Culture = input.Culture.Trim();
            input.Value = input.Value.Trim();

            bool resourceExists = await _db.AppResources.AnyAsync(
                x => x.Code == input.Code
                    && x.Culture == input.Culture,
                cancellationToken);

            if (resourceExists)
            {
                return AppResultModel<string>.Fail("Resource already exists.");
            }

            var entity = new AppResource
            {
                Id = AppIdGenerator.GenerateId(),
                Code = input.Code,
                Culture = input.Culture,
                Value = input.Value,
                Protected = input.Protected
            };

            _db.AppResources.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);

            return AppResultModel<string>.Ok(entity.Id);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<string>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<bool>> UpdateResourceAsync(AppResourceModel input, CancellationToken cancellationToken = default)
    {
        try
        {
            if (input == null)
            {
                return AppResultModel<bool>.Fail("Input cannot be null.");
            }

            if (string.IsNullOrWhiteSpace(input.Id))
            {
                return AppResultModel<bool>.Fail("Id is required.");
            }

            if (string.IsNullOrWhiteSpace(input.Value))
            {
                return AppResultModel<bool>.Fail("Value is required.");
            }

            var entity = await _db.AppResources.FirstOrDefaultAsync(
                x => x.Id == input.Id,
                cancellationToken);

            if (entity == null)
            {
                return AppResultModel<bool>.Fail("Data not found.");
            }

            if (entity.Protected)
            {
                input.Code = entity.Code;
                input.Culture = entity.Culture;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(input.Code))
                {
                    return AppResultModel<bool>.Fail("Code is required.");
                }

                if (string.IsNullOrWhiteSpace(input.Culture))
                {
                    return AppResultModel<bool>.Fail("Culture is required.");
                }

                input.Code = input.Code.Trim();
                input.Culture = input.Culture.Trim();

                var resourceExists = await _db.AppResources.AnyAsync(
                    x => x.Code == input.Code
                        && x.Culture == input.Culture
                        && x.Id != entity.Id,
                    cancellationToken);

                if (resourceExists)
                {
                    return AppResultModel<bool>.Fail("Resource already exists.");
                }
            }

            input.Value = input.Value.Trim();

            entity.Code = input.Code;
            entity.Culture = input.Culture;
            entity.Value = input.Value;

            await _db.SaveChangesAsync(cancellationToken);

            return AppResultModel<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<bool>.Fail($"[{errorCode}] {errorMessage}");
        }
    }

    public async Task<AppResultModel<bool>> DeleteResourceAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            var entity = await _db.AppResources.FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

            if (entity == null)
            {
                return AppResultModel<bool>.Fail("Data not found.");
            }

            if (entity.Protected)
            {
                return AppResultModel<bool>.Fail("Cannot delete a protected resource.");
            }

            _db.AppResources.Remove(entity);
            await _db.SaveChangesAsync(cancellationToken);

            return AppResultModel<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            var errorCode = AppIdGenerator.GenerateId();
            var errorMessage = "An error occurred.";
            _logger.LogError(ex, $"[{errorCode}] {errorMessage}");
            return AppResultModel<bool>.Fail($"[{errorCode}] {errorMessage}");
        }
    }


    public async Task<string> GetResourceValueAsync(string code, string? culture = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return code ?? string.Empty;

        code = code.Trim();

        // Determine culture priority.
        var cultures = new List<string>();

        void AddCulture(CultureInfo current)
        {
            while (true)
            {
                if (!cultures.Contains(
                    current.Name,
                    StringComparer.OrdinalIgnoreCase))
                {
                    cultures.Add(current.Name);
                }

                if (current.Parent.Equals(CultureInfo.InvariantCulture))
                    break;

                current = current.Parent;
            }
        }

        AddCulture(string.IsNullOrWhiteSpace(culture)
            ? CultureInfo.CurrentUICulture
            : CultureInfo.GetCultureInfo(culture));

        AddCulture(_defaultCulture);

        // Query only the exact resource code.
        var resources = await _db.AppResources
            .AsNoTracking()
            .Where(x =>
                x.Code == code &&
                cultures.Contains(x.Culture))
            .Select(x => new
            {
                x.Culture,
                x.Value
            })
            .ToListAsync(cancellationToken);

        // Resolve by culture priority.
        foreach (var currentCulture in cultures)
        {
            var resource = resources.FirstOrDefault(x =>
                string.Equals(
                    x.Culture,
                    currentCulture,
                    StringComparison.OrdinalIgnoreCase));

            if (resource != null)
                return resource.Value ?? code;
        }

        // Resource not found.
        return code;
    }


    public async Task<Dictionary<string, string>> GetResourceValueAsync(IEnumerable<string> codes, string? culture = null, CancellationToken cancellationToken = default)
    {
        var requestedCodes = codes?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        var result = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        if (requestedCodes.Count == 0)
            return result;

        // Determine culture priority.
        var cultures = new List<string>();

        void AddCulture(CultureInfo current)
        {
            while (true)
            {
                if (!cultures.Contains(
                    current.Name,
                    StringComparer.OrdinalIgnoreCase))
                {
                    cultures.Add(current.Name);
                }

                if (current.Parent.Equals(CultureInfo.InvariantCulture))
                    break;

                current = current.Parent;
            }
        }

        AddCulture(string.IsNullOrWhiteSpace(culture)
            ? CultureInfo.CurrentUICulture
            : CultureInfo.GetCultureInfo(culture));

        AddCulture(_defaultCulture);

        // Query all requested resources in one database query.
        var resources = await _db.AppResources
            .AsNoTracking()
            .Where(x =>
                requestedCodes.Contains(x.Code) &&
                cultures.Contains(x.Culture))
            .Select(x => new
            {
                x.Code,
                x.Culture,
                x.Value
            })
            .ToListAsync(cancellationToken);

        // Resolve each code according to culture priority.
        foreach (var code in requestedCodes)
        {
            var resource = cultures
                .Select(currentCulture => resources.FirstOrDefault(x =>
                    string.Equals(
                        x.Code,
                        code,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        x.Culture,
                        currentCulture,
                        StringComparison.OrdinalIgnoreCase)))
                .FirstOrDefault(x => x != null);

            result[code] = resource?.Value ?? code;
        }

        return result;
    }


    #endregion

}
