namespace Application.Services;

public interface IAppResourceService
{
    string? GetValue(string code);

    Dictionary<string, string> GetValues(
        bool includeParentCultures,
        string? code = null);
}