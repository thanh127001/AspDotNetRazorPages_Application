namespace Application.Services;

public interface IAppRuntimeService
{
    string? AccessCode { get; }
    bool IsUnlocked { get; }
    int FailedAttempts { get; }
    bool IsLocked { get; }

    void SetAccessCode(string accessCode);
    void ClearAccessCode();
    void RegisterFailedAttempt();

    Task<bool> CacheAllAsync();
}