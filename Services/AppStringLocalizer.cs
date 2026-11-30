using Application.Models;
using Microsoft.Extensions.Localization;
using System.Globalization;

namespace Application.Services;

public class AppStringLocalizer : IStringLocalizer
{
    private readonly IAppResourceService _appResourceService;

    private AppLocalizedResource? _root;

    public AppStringLocalizer(
        IAppResourceService appResourceService)
    {
        _appResourceService = appResourceService;
    }

    private AppLocalizedResource GetRoot()
    {
        if (_root != null)
            return _root;

        var root = new AppLocalizedResource(string.Empty);

        var resources = _appResourceService.GetValues(true);

        foreach (var resource in resources)
        {
            root.Add(resource.Key, resource.Value);
        }

        _root = root;

        return _root;
    }

    public AppLocalizedResource this[string name]
    {
        get
        {
            return GetRoot()[name];
        }
    }

    public AppLocalizedResource this[
        string name, params object[] arguments]
    {
        get
        {
            var localized = this[name];

            var values = arguments.Select(argument =>
            {
                if (argument is not string code)
                    return argument;

                var translation = this[code];

                return translation.HasValue
                    ? translation.Value
                    : argument;

            }).ToArray();

            return new AppLocalizedResource(name)
            {
                Value = string.Format(
                    CultureInfo.CurrentCulture,
                    localized.ToString(),
                    values)
            };
        }
    }

    LocalizedString IStringLocalizer.this[string name]
    {
        get
        {
            var resource = this[name];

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
            var resource = this[name, arguments];

            return new LocalizedString(
                name,
                resource.ToString(),
                !this[name].HasValue);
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