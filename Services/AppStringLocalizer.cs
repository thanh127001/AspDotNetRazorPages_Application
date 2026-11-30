using Application.Models;
using Microsoft.Extensions.Localization;
using System.Globalization;

namespace Application.Services;

public class AppStringLocalizer : IStringLocalizer
{
    private readonly IAppResourceService _appResourceService;

    public AppStringLocalizer(
        IAppResourceService appResourceService)
    {
        _appResourceService = appResourceService;
    }

    private AppLocalizedResource GetResource(string code)
    {
        var root = new AppLocalizedResource(string.Empty);

        var resources = _appResourceService.GetValues(
            true,
            code);

        foreach (var resource in resources)
        {
            root.Add(resource.Key, resource.Value);
        }

        return root[code];
    }

    private string FormatValue(
        string value,
        params object[] arguments)
    {
        var values = arguments.Select(argument =>
        {
            if (argument is not string code)
                return argument;

            return _appResourceService.GetValue(code)
                ?? argument;

        }).ToArray();

        return string.Format(
            CultureInfo.CurrentCulture,
            value,
            values);
    }

    public AppLocalizedResource this[string name]
    {
        get
        {
            return GetResource(name);
        }
    }

    public AppLocalizedResource this[
        string name, params object[] arguments]
    {
        get
        {
            var localized = GetResource(name);

            return new AppLocalizedResource(name)
            {
                Value = FormatValue(
                    localized.ToString(),
                    arguments)
            };
        }
    }

    LocalizedString IStringLocalizer.this[string name]
    {
        get
        {
            var resource = GetResource(name);

            return new LocalizedString(
                name,
                resource.ToString(),
                !resource.HasValue);
        }
    }

    LocalizedString IStringLocalizer.this[
        string name, params object[] arguments]
    {
        get
        {
            var resource = GetResource(name);

            return new LocalizedString(
                name,
                FormatValue(
                    resource.ToString(),
                    arguments),
                !resource.HasValue);
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(
        bool includeParentCultures)
    {
        return _appResourceService
            .GetValues(includeParentCultures)
            .Select(x => new LocalizedString(
                x.Key,
                x.Value,
                false));
    }
}