
using System.Collections.Concurrent;

namespace Application.Services;

public class AppRuntimeService : IAppRuntimeService
{
    private static readonly TimeSpan LoginGateTokenLifetime =
        TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<Guid, DateTimeOffset>
        _loginGateTokens = new();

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

    // Tạo GUID mới, lưu trong memory 5 phút.
    public string CreateLoginGateToken()
    {
        RemoveExpiredLoginGateTokens();

        var token = Guid.NewGuid();

        _loginGateTokens[token] =
            DateTimeOffset.UtcNow.Add(LoginGateTokenLifetime);

        return token.ToString("D");
    }

    // Kiểm tra GUID có tồn tại và còn hạn không.
    public bool ValidateLoginGateToken(string? token)
    {
        if (!Guid.TryParseExact(token, "D", out var guid))
            return false;

        if (!_loginGateTokens.TryGetValue(guid, out var expiresAt))
            return false;

        if (DateTimeOffset.UtcNow >= expiresAt)
        {
            _loginGateTokens.TryRemove(guid, out _);
            return false;
        }

        return true;
    }

    // Thu hồi GUID.
    public void RevokeLoginGateToken(string? token)
    {
        if (Guid.TryParseExact(token, "D", out var guid))
        {
            _loginGateTokens.TryRemove(guid, out _);
        }
    }

    private void RemoveExpiredLoginGateTokens()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var item in _loginGateTokens)
        {
            if (now >= item.Value)
            {
                _loginGateTokens.TryRemove(item.Key, out _);
            }
        }
    }

    public async Task<bool> CacheAllAsync()
    {
        return true;
    }
}
