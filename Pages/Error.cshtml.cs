using System.Diagnostics;
using Application.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;


namespace Application.Pages;



// Không lưu cache của trang lỗi; cho phép xử lý lại POST mà không kiểm tra antiforgery token.
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : AppPageModel
{
    // _logger ghi thông tin lỗi và RequestId để tra cứu trong log.
    private readonly ILogger<ErrorModel> _logger;
    private readonly IAppCoreService _core;

    // Nhận ILogger<ErrorModel> từ hệ thống đăng ký dịch vụ.
    public ErrorModel(ILogger<ErrorModel> logger, IAppCoreService core)
    {
        _logger = logger;
        _core = core;
    }

    // RequestId liên kết thông báo trên giao diện với bản ghi trong log.
    public string? RequestId { get; private set; }
    // ErrorStatusCode lưu HTTP status được trả về cho yêu cầu hiện tại.
    public int ErrorStatusCode { get; private set; }
    // ErrorMessage chứa thông báo tiếng Anh, không chứa chi tiết exception.
    public string ErrorMessage { get; private set; } = string.Empty;

    // ShowRequestId cho biết giao diện có cần hiển thị RequestId hay không.
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    // Khi chạy lại yêu cầu lỗi, middleware giữ nguyên phương thức HTTP ban đầu.
    // OnGet nhận statusCode từ query string và chuyển cho LoadError.
    public async Task OnGetAsync(int? statusCode)
    {
        await LoadErrorAsync(statusCode);
    }

    // OnPost xử lý lỗi từ yêu cầu POST theo cùng quy trình của OnGet.
    public async Task OnPostAsync(int? statusCode)
    {
        await LoadErrorAsync(statusCode);
    }

    // OnPut xử lý lỗi từ yêu cầu PUT.
    public async Task OnPutAsync(int? statusCode)
    {
        await LoadErrorAsync(statusCode);
    }

    // OnPatch xử lý lỗi từ yêu cầu PATCH.
    public async Task OnPatchAsync(int? statusCode)
    {
        await LoadErrorAsync(statusCode);
    }

    // OnDelete xử lý lỗi từ yêu cầu DELETE.
    public async Task OnDeleteAsync(int? statusCode)
    {
        await LoadErrorAsync(statusCode);
    }

    // OnHead chuẩn bị HTTP status và header cho yêu cầu HEAD.
    public async Task OnHeadAsync(int? statusCode)
    {
        await LoadErrorAsync(statusCode);
    }

    // OnOptions xử lý lỗi từ yêu cầu OPTIONS.
    public async Task OnOptionsAsync(int? statusCode)
    {
        await LoadErrorAsync(statusCode);
    }

    // LoadError xác định ErrorStatusCode, chuẩn bị ErrorMessage và ghi log.
    private async Task LoadErrorAsync(int? statusCode)
    {
        // Ưu tiên Activity.Current.Id; dùng HttpContext.TraceIdentifier nếu không có.
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        // exception chứa exception gốc; statusError chứa đường dẫn trước khi chạy lại /Error.
        var exception = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        var statusError = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();

        // Ưu tiên exception, tiếp theo là Response.StatusCode, rồi đến statusCode hợp lệ.
        if (exception is not null)
        {
            ErrorStatusCode = 500;
        }
        else if (statusError is not null && Response.StatusCode is >= 400 and <= 599)
        {
            ErrorStatusCode = Response.StatusCode;
        }
        else if (statusCode is >= 400 and <= 599)
        {
            ErrorStatusCode = statusCode.Value;
        }
        else
        {
            // Mặc định dùng 500 khi không có thông tin lỗi hoặc statusCode không hợp lệ.
            ErrorStatusCode = 500;
        }

        // Giữ HTTP status của Response nhất quán với ErrorStatusCode trên giao diện.
        Response.StatusCode = ErrorStatusCode;
        // Chọn ErrorMessage theo ErrorStatusCode; các lỗi từ 500 dùng thông báo chung.
        ErrorMessage = ErrorStatusCode switch
        {
            400 => await _core.GetResourceValueAsync("Error.InvalidRequest"),
            401 => await _core.GetResourceValueAsync("Error.LoginRequired"),
            403 => await _core.GetResourceValueAsync("Error.AccessDenied"),
            404 => await _core.GetResourceValueAsync("Error.NotFound"),
            405 => await _core.GetResourceValueAsync("Error.MethodNotAllowed"),
            429 => await _core.GetResourceValueAsync("Error.TooManyRequests"),
            >= 500 => await _core.GetResourceValueAsync("Error.SystemError"),
            _ => await _core.GetResourceValueAsync("Error.RequestFailed")
        };

        // originalPath ưu tiên đường dẫn gốc trong exception hoặc statusError.
        var originalPath = exception?.Path ?? statusError?.OriginalPath ?? Request.Path.Value;
        // Ghi exception.Error ở mức Error kèm RequestId, không đưa chi tiết ra giao diện.
        if (exception is not null)
        {
            _logger.LogError(exception.Error,
                "System error at {OriginalPath}. RequestId: {RequestId}", originalPath, RequestId);
        }
        else
        {
            // Ghi lỗi HTTP ở mức Warning kèm ErrorMessage để mô tả ErrorStatusCode trong log.
            // Giữ originalPath và RequestId để tra cứu yêu cầu liên quan.
            _logger.LogWarning(
                "HTTP error {StatusCode} at {OriginalPath}. Message: {ErrorMessage}. RequestId: {RequestId}",
                ErrorStatusCode, originalPath, ErrorMessage, RequestId);
        }
    }
}

