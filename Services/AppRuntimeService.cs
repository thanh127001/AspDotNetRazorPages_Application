namespace Application.Services;

public class AppRuntimeService : IAppRuntimeService
{
    public string? AccessCode { get; private set; }

    public bool IsUnlocked =>
        !string.IsNullOrWhiteSpace(AccessCode);

    public int FailedAttempts { get; private set; }

    public bool IsLocked => FailedAttempts >= 3;

    public void SetAccessCode(string accessCode)
    {
        AccessCode = accessCode;
    }

    public void ClearAccessCode()
    {
        AccessCode = null;
    }

    public void RegisterFailedAttempt()
    {
        if (!IsLocked)
        {
            FailedAttempts++;
        }
    }

    public async Task<bool> CacheAllAsync()
    {
        return true;
    }
}