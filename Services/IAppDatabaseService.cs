namespace Application.Services;

public interface IAppDatabaseService
{
    Task<bool> TryUnlockAsync(string accessCode);
}