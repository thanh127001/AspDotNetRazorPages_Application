using Application.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace Application.Services;

public class AppResourceService : IAppResourceService
{
    private readonly AppDbContext _db;
    private readonly CultureInfo _defaultCulture;

    public AppResourceService(
        AppDbContext db,
        IOptions<RequestLocalizationOptions> options)
    {
        _db = db;
        _defaultCulture = options.Value
            .DefaultRequestCulture.UICulture;
    }

    private IEnumerable<string> GetCultures(
        bool includeParentCultures = true)
    {
        var cultures = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var culture = CultureInfo.CurrentUICulture;

        while (true)
        {
            if (cultures.Add(culture.Name))
                yield return culture.Name;

            if (!includeParentCultures ||
                culture.Parent.Equals(CultureInfo.InvariantCulture))
                break;

            culture = culture.Parent;
        }

        if (includeParentCultures)
        {
            culture = _defaultCulture;

            while (true)
            {
                if (cultures.Add(culture.Name))
                    yield return culture.Name;

                if (culture.Parent.Equals(CultureInfo.InvariantCulture))
                    break;

                culture = culture.Parent;
            }

            if (cultures.Add(string.Empty))
                yield return string.Empty;
        }
    }

    public string? GetValue(string code)
    {
        foreach (var culture in GetCultures())
        {
            var value = _db.AppResources
                .AsNoTracking()
                .Where(x => x.Code == code &&
                            x.Culture == culture)
                .Select(x => x.Value)
                .FirstOrDefault();

            if (value != null)
                return value;
        }

        return null;
    }

    public Dictionary<string, string> GetValues(
        bool includeParentCultures,
        string? code = null)
    {
        var values = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var culture in GetCultures(includeParentCultures))
        {
            var query = _db.AppResources
                .AsNoTracking()
                .Where(x => x.Culture == culture);

            if (code != null)
            {
                var prefix = code + ".";

                query = query.Where(x =>
                    x.Code == code ||
                    x.Code.StartsWith(prefix));
            }

            var resources = query
                .Select(x => new { x.Code, x.Value })
                .ToList();

            foreach (var resource in resources)
            {
                values.TryAdd(
                    resource.Code,
                    resource.Value);
            }
        }

        return values;
    }
}