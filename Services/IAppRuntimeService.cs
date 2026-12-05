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

    // Login Gate Token
    string CreateLoginGateToken();
    bool ValidateLoginGateToken(string? token);
    void RevokeLoginGateToken(string? token);

    Task<bool> CacheAllAsync();
}