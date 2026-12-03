using System.Threading;
using Application.Models;

namespace Application.Services;

public class AppInitiationService : IAppInitiationService
{
    private static int _initiated = 0;

    private readonly IAppCoreService _core;
    private readonly ILogger<AppInitiationService> _logger;

    public AppInitiationService(
        IAppCoreService core,
        ILogger<AppInitiationService> logger)
    {
        _core = core;
        _logger = logger;
    }

    #region Initiation

    public async Task<bool> InitiateAsync()
    {
        if (Interlocked.CompareExchange(ref _initiated, 1, 0) != 0)
        {
            return false;
        }

        _logger.LogInformation("Application initiation started.");

        var settingsResult = await InitiateResourcesAsync();
        if (!settingsResult)
        {
            _logger.LogError("Application initiation failed during resource initiation.");
            return false;
        }

        var usersResult = await InitiateUsersAsync();
        if (!usersResult)
        {
            _logger.LogError("Application initiation failed during users initiation.");
            return false;
        }

        _logger.LogInformation("Application initiation completed.");
        return true;
    }

    #endregion

    #region Resources
    public async Task<bool> InitiateResourcesAsync()
    {
        var existingResources = await _core.GetResourcesAsync();
        if (!existingResources.Success || existingResources.Data == null)
        {
            _logger.LogError("Failed to retrieve existing resources.");
            foreach (var error in existingResources.Messages)
            {
                _logger.LogError("Error: {Error}", error);
            }

            return false;
        }

        var defaults = new List<AppResourceModel>
        {
            // Setting
            new() { Code = "Setting.AppName", Type = "text", Culture = "en", Value = "Application" },
            new() { Code = "Setting.AppDescription", Type = "text", Culture = "en", Value = "ASP.NET Core Razor Pages Application" },
            new() { Code = "Setting.AppDescription", Type = "text", Culture = "vi", Value = "Ứng dụng ASP.NET Core Razor Pages" },
            new() { Code = "Setting.AppDescription", Type = "text", Culture = "zh", Value = "ASP.NET Core Razor Pages 应用程序" },
            new() { Code = "Setting.AppCopyright", Type = "text", Culture = "en", Value = "Copyright © 2026" },
            new() { Code = "Setting.AppIcon", Type = "text", Culture = "en", Value = "-" },
            new() { Code = "Setting.Favicon", Type = "text", Culture = "en", Value = "-" },

            // Home
            new() { Code = "Home.Title", Type = "text", Culture = "en", Value = "Home" },
            new() { Code = "Home.Title", Type = "text", Culture = "vi", Value = "Trang chủ" },
            new() { Code = "Home.Title", Type = "text", Culture = "zh", Value = "首页" },
            new() { Code = "Home.Body", Type = "text", Culture = "en", Value = "Welcome to the application!" },
            new() { Code = "Home.Body", Type = "text", Culture = "vi", Value = "Chào mừng bạn đến với ứng dụng!" },
            new() { Code = "Home.Body", Type = "text", Culture = "zh", Value = "欢迎使用本应用！" },

            // Culture
            new() { Code = "Culture.Title", Type = "text", Culture = "en", Value = "Language" },
            new() { Code = "Culture.Title", Type = "text", Culture = "vi", Value = "Ngôn ngữ" },
            new() { Code = "Culture.Title", Type = "text", Culture = "zh", Value = "语言" },
            new() { Code = "Culture.Body", Type = "text", Culture = "en", Value = "Select your preferred language." },
            new() { Code = "Culture.Body", Type = "text", Culture = "vi", Value = "Chọn ngôn ngữ bạn muốn sử dụng." },
            new() { Code = "Culture.Body", Type = "text", Culture = "zh", Value = "选择您首选的语言。" },

            // Information
            new() { Code = "Information.Title", Type = "text", Culture = "en", Value = "Information" },
            new() { Code = "Information.Title", Type = "text", Culture = "vi", Value = "Thông tin" },
            new() { Code = "Information.Title", Type = "text", Culture = "zh", Value = "信息" },
            new() { Code = "Information.Body", Type = "text", Culture = "en", Value = "General information about the application." },
            new() { Code = "Information.Body", Type = "text", Culture = "vi", Value = "Thông tin chung về ứng dụng." },
            new() { Code = "Information.Body", Type = "text", Culture = "zh", Value = "有关本应用的基本信息。" },

            // About
            new() { Code = "About.Title", Type = "text", Culture = "en", Value = "About" },
            new() { Code = "About.Title", Type = "text", Culture = "vi", Value = "Giới thiệu" },
            new() { Code = "About.Title", Type = "text", Culture = "zh", Value = "关于" },
            new() { Code = "About.Body", Type = "text", Culture = "en", Value = "Learn more about the application." },
            new() { Code = "About.Body", Type = "text", Culture = "vi", Value = "Tìm hiểu thêm về ứng dụng." },
            new() { Code = "About.Body", Type = "text", Culture = "zh", Value = "了解有关本应用的更多信息。" },

            // Contact
            new() { Code = "Contact.Title", Type = "text", Culture = "en", Value = "Contact" },
            new() { Code = "Contact.Title", Type = "text", Culture = "vi", Value = "Liên hệ" },
            new() { Code = "Contact.Title", Type = "text", Culture = "zh", Value = "联系" },
            new() { Code = "Contact.Body", Type = "text", Culture = "en", Value = "Get in touch for support, feedback, or inquiries." },
            new() { Code = "Contact.Body", Type = "text", Culture = "vi", Value = "Liên hệ để được hỗ trợ, gửi phản hồi hoặc đặt câu hỏi." },
            new() { Code = "Contact.Body", Type = "text", Culture = "zh", Value = "如需支持、反馈或咨询，请联系我们。" },

            // Privacy
            new() { Code = "Privacy.Title", Type = "text", Culture = "en", Value = "Privacy Policy" },
            new() { Code = "Privacy.Title", Type = "text", Culture = "vi", Value = "Chính sách bảo mật" },
            new() { Code = "Privacy.Title", Type = "text", Culture = "zh", Value = "隐私政策" },
            new() { Code = "Privacy.Body", Type = "text", Culture = "en", Value = "Information about how personal data is collected, used, and protected." },
            new() { Code = "Privacy.Body", Type = "text", Culture = "vi", Value = "Thông tin về cách dữ liệu cá nhân được thu thập, sử dụng và bảo vệ." },
            new() { Code = "Privacy.Body", Type = "text", Culture = "zh", Value = "有关个人数据如何被收集、使用和保护的信息。" },

            // Terms
            new() { Code = "Terms.Title", Type = "text", Culture = "en", Value = "Terms of Service" },
            new() { Code = "Terms.Title", Type = "text", Culture = "vi", Value = "Điều khoản dịch vụ" },
            new() { Code = "Terms.Title", Type = "text", Culture = "zh", Value = "服务条款" },
            new() { Code = "Terms.Body", Type = "text", Culture = "en", Value = "Terms and conditions for using the application." },
            new() { Code = "Terms.Body", Type = "text", Culture = "vi", Value = "Các điều khoản và điều kiện sử dụng ứng dụng." },
            new() { Code = "Terms.Body", Type = "text", Culture = "zh", Value = "使用本应用的条款和条件。" },

            // Account
            new() { Code = "Account.Title", Type = "text", Culture = "en", Value = "Account" },
            new() { Code = "Account.Title", Type = "text", Culture = "vi", Value = "Tài khoản" },
            new() { Code = "Account.Title", Type = "text", Culture = "zh", Value = "账户" },
            new() { Code = "Account.Body", Type = "text", Culture = "en", Value = "View and manage your account information." },
            new() { Code = "Account.Body", Type = "text", Culture = "vi", Value = "Xem và quản lý thông tin tài khoản của bạn." },
            new() { Code = "Account.Body", Type = "text", Culture = "zh", Value = "查看和管理您的账户信息。" },

            // Login
            new() { Code = "Login.Title", Type = "text", Culture = "en", Value = "Login" },
            new() { Code = "Login.Title", Type = "text", Culture = "vi", Value = "Đăng nhập" },
            new() { Code = "Login.Title", Type = "text", Culture = "zh", Value = "登录" },
            new() { Code = "Login.Body", Type = "text", Culture = "en", Value = "Log in to access your account." },
            new() { Code = "Login.Body", Type = "text", Culture = "vi", Value = "Đăng nhập để truy cập tài khoản của bạn." },
            new() { Code = "Login.Body", Type = "text", Culture = "zh", Value = "登录以访问您的账户。" },

            // Logout
            new() { Code = "Logout.Title", Type = "text", Culture = "en", Value = "Logout" },
            new() { Code = "Logout.Title", Type = "text", Culture = "vi", Value = "Đăng xuất" },
            new() { Code = "Logout.Title", Type = "text", Culture = "zh", Value = "退出登录" },
            new() { Code = "Logout.Content", Type = "text", Culture = "en", Value = "Are you sure you want to log out?" },
            new() { Code = "Logout.Content", Type = "text", Culture = "vi", Value = "Bạn có chắc chắn muốn đăng xuất không?" },
            new() { Code = "Logout.Content", Type = "text", Culture = "zh", Value = "您确定要退出登录吗？" },

            // Administration
            new() { Code = "Administration.Title", Type = "text", Culture = "en", Value = "Administration" },
            new() { Code = "Administration.Title", Type = "text", Culture = "vi", Value = "Quản trị" },
            new() { Code = "Administration.Title", Type = "text", Culture = "zh", Value = "管理" },
            new() { Code = "Administration.Body", Type = "text", Culture = "en", Value = "Manage and configure the application." },
            new() { Code = "Administration.Body", Type = "text", Culture = "vi", Value = "Quản lý và cấu hình ứng dụng." },
            new() { Code = "Administration.Body", Type = "text", Culture = "zh", Value = "管理和配置本应用。" },

            // User
            new() { Code = "User.List.Title", Type = "text", Culture = "en", Value = "Users" },
            new() { Code = "User.List.Title", Type = "text", Culture = "vi", Value = "Người dùng" },
            new() { Code = "User.List.Title", Type = "text", Culture = "zh", Value = "用户" },
            new() { Code = "User.List.Body", Type = "text", Culture = "en", Value = "Manage user accounts, roles, and statuses." },
            new() { Code = "User.List.Body", Type = "text", Culture = "vi", Value = "Quản lý tài khoản, vai trò và trạng thái người dùng." },
            new() { Code = "User.List.Body", Type = "text", Culture = "zh", Value = "管理用户账户、角色和状态。" },
            new() { Code = "User.Details.Title", Type = "text", Culture = "en", Value = "User Details" },
            new() { Code = "User.Details.Title", Type = "text", Culture = "vi", Value = "Chi tiết người dùng" },
            new() { Code = "User.Details.Title", Type = "text", Culture = "zh", Value = "用户详情" },
            new() { Code = "User.Details.Body", Type = "text", Culture = "en", Value = "View user account information." },
            new() { Code = "User.Details.Body", Type = "text", Culture = "vi", Value = "Xem thông tin tài khoản người dùng." },
            new() { Code = "User.Details.Body", Type = "text", Culture = "zh", Value = "查看用户账户信息。" },
            new() { Code = "User.Create.Title", Type = "text", Culture = "en", Value = "Create User" },
            new() { Code = "User.Create.Title", Type = "text", Culture = "vi", Value = "Tạo người dùng" },
            new() { Code = "User.Create.Title", Type = "text", Culture = "zh", Value = "创建用户" },
            new() { Code = "User.Create.Body", Type = "text", Culture = "en", Value = "Create a new user account." },
            new() { Code = "User.Create.Body", Type = "text", Culture = "vi", Value = "Tạo một tài khoản người dùng mới." },
            new() { Code = "User.Create.Body", Type = "text", Culture = "zh", Value = "创建一个新的用户账户。" },
            new() { Code = "User.Edit.Title", Type = "text", Culture = "en", Value = "Edit User" },
            new() { Code = "User.Edit.Title", Type = "text", Culture = "vi", Value = "Chỉnh sửa người dùng" },
            new() { Code = "User.Edit.Title", Type = "text", Culture = "zh", Value = "编辑用户" },
            new() { Code = "User.Edit.Body", Type = "text", Culture = "en", Value = "Edit user account information." },
            new() { Code = "User.Edit.Body", Type = "text", Culture = "vi", Value = "Chỉnh sửa thông tin tài khoản người dùng." },
            new() { Code = "User.Edit.Body", Type = "text", Culture = "zh", Value = "编辑用户账户信息。" },
            new() { Code = "User.Delete.Title", Type = "text", Culture = "en", Value = "Delete User" },
            new() { Code = "User.Delete.Title", Type = "text", Culture = "vi", Value = "Xóa người dùng" },
            new() { Code = "User.Delete.Title", Type = "text", Culture = "zh", Value = "删除用户" },
            new() { Code = "User.Delete.Body", Type = "text", Culture = "en", Value = "Are you sure you want to delete this user account?" },
            new() { Code = "User.Delete.Body", Type = "text", Culture = "vi", Value = "Bạn có chắc chắn muốn xóa tài khoản người dùng này không?" },
            new() { Code = "User.Delete.Body", Type = "text", Culture = "zh", Value = "您确定要删除此用户账户吗？" },

            // Resource
            new() { Code = "Resource.List.Title", Type = "text", Culture = "en", Value = "Resources" },
            new() { Code = "Resource.List.Title", Type = "text", Culture = "vi", Value = "Tài nguyên" },
            new() { Code = "Resource.List.Title", Type = "text", Culture = "zh", Value = "资源" },
            new() { Code = "Resource.List.Body", Type = "text", Culture = "en", Value = "Manage application resources and translations." },
            new() { Code = "Resource.List.Body", Type = "text", Culture = "vi", Value = "Quản lý tài nguyên và bản dịch của ứng dụng." },
            new() { Code = "Resource.List.Body", Type = "text", Culture = "zh", Value = "管理应用资源和翻译。" },
            new() { Code = "Resource.Details.Title", Type = "text", Culture = "en", Value = "Resource Details" },
            new() { Code = "Resource.Details.Title", Type = "text", Culture = "vi", Value = "Chi tiết tài nguyên" },
            new() { Code = "Resource.Details.Title", Type = "text", Culture = "zh", Value = "资源详情" },
            new() { Code = "Resource.Details.Body", Type = "text", Culture = "en", Value = "View resource information." },
            new() { Code = "Resource.Details.Body", Type = "text", Culture = "vi", Value = "Xem thông tin tài nguyên." },
            new() { Code = "Resource.Details.Body", Type = "text", Culture = "zh", Value = "查看资源信息。" },
            new() { Code = "Resource.Create.Title", Type = "text", Culture = "en", Value = "Create Resource" },
            new() { Code = "Resource.Create.Title", Type = "text", Culture = "vi", Value = "Tạo tài nguyên" },
            new() { Code = "Resource.Create.Title", Type = "text", Culture = "zh", Value = "创建资源" },
            new() { Code = "Resource.Create.Body", Type = "text", Culture = "en", Value = "Create a new resource." },
            new() { Code = "Resource.Create.Body", Type = "text", Culture = "vi", Value = "Tạo một tài nguyên mới." },
            new() { Code = "Resource.Create.Body", Type = "text", Culture = "zh", Value = "创建新资源。" },
            new() { Code = "Resource.Edit.Title", Type = "text", Culture = "en", Value = "Edit Resource" },
            new() { Code = "Resource.Edit.Title", Type = "text", Culture = "vi", Value = "Chỉnh sửa tài nguyên" },
            new() { Code = "Resource.Edit.Title", Type = "text", Culture = "zh", Value = "编辑资源" },
            new() { Code = "Resource.Edit.Body", Type = "text", Culture = "en", Value = "Edit resource information." },
            new() { Code = "Resource.Edit.Body", Type = "text", Culture = "vi", Value = "Chỉnh sửa thông tin tài nguyên." },
            new() { Code = "Resource.Edit.Body", Type = "text", Culture = "zh", Value = "编辑资源信息。" },
            new() { Code = "Resource.Delete.Title", Type = "text", Culture = "en", Value = "Delete Resource" },
            new() { Code = "Resource.Delete.Title", Type = "text", Culture = "vi", Value = "Xóa tài nguyên" },
            new() { Code = "Resource.Delete.Title", Type = "text", Culture = "zh", Value = "删除资源" },
            new() { Code = "Resource.Delete.Body", Type = "text", Culture = "en", Value = "Are you sure you want to delete this resource?" },
            new() { Code = "Resource.Delete.Body", Type = "text", Culture = "vi", Value = "Bạn có chắc chắn muốn xóa tài nguyên này không?" },
            new() { Code = "Resource.Delete.Body", Type = "text", Culture = "zh", Value = "您确定要删除此资源吗？" },

            // File
            new() { Code = "File.List.Title", Type = "text", Culture = "en", Value = "Files" },
            new() { Code = "File.List.Title", Type = "text", Culture = "vi", Value = "Tệp" },
            new() { Code = "File.List.Title", Type = "text", Culture = "zh", Value = "文件" },
            new() { Code = "File.List.Body", Type = "text", Culture = "en", Value = "Upload, organize, and manage files and folders." },
            new() { Code = "File.List.Body", Type = "text", Culture = "vi", Value = "Tải lên, sắp xếp và quản lý tệp và thư mục." },
            new() { Code = "File.List.Body", Type = "text", Culture = "zh", Value = "上传、整理和管理文件及文件夹。" },
            new() { Code = "File.Rename.Title", Type = "text", Culture = "en", Value = "Rename" },
            new() { Code = "File.Rename.Title", Type = "text", Culture = "vi", Value = "Đổi tên" },
            new() { Code = "File.Rename.Title", Type = "text", Culture = "zh", Value = "重命名" },
            new() { Code = "File.Rename.NewName", Type = "text", Culture = "en", Value = "New Name" },
            new() { Code = "File.Rename.NewName", Type = "text", Culture = "vi", Value = "Tên mới" },
            new() { Code = "File.Rename.NewName", Type = "text", Culture = "zh", Value = "新名称" },
            new() { Code = "File.Move.Title", Type = "text", Culture = "en", Value = "Move" },
            new() { Code = "File.Move.Title", Type = "text", Culture = "vi", Value = "Di chuyển" },
            new() { Code = "File.Move.Title", Type = "text", Culture = "zh", Value = "移动" },
            new() { Code = "File.Move.Destination", Type = "text", Culture = "en", Value = "Destination folder" },
            new() { Code = "File.Move.Destination", Type = "text", Culture = "vi", Value = "Thư mục đích" },
            new() { Code = "File.Move.Destination", Type = "text", Culture = "zh", Value = "目标文件夹" },
            new() { Code = "File.Move.Help", Type = "text", Culture = "en", Value = "Relative to Files. Leave empty for root." },
            new() { Code = "File.Move.Help", Type = "text", Culture = "vi", Value = "Tương đối với Files. Để trống để về thư mục gốc." },
            new() { Code = "File.Move.Help", Type = "text", Culture = "zh", Value = "相对于 Files。留空表示根目录。" },


            // Error
            new() { Code = "Error.Title", Type = "text", Culture = "en", Value = "Error" },
            new() { Code = "Error.Title", Type = "text", Culture = "vi", Value = "Lỗi" },
            new() { Code = "Error.Title", Type = "text", Culture = "zh", Value = "错误" },
            new() { Code = "Error.InvalidRequest", Type = "text", Culture = "en", Value = "Invalid request." },
            new() { Code = "Error.InvalidRequest", Type = "text", Culture = "vi", Value = "Yêu cầu không hợp lệ." },
            new() { Code = "Error.InvalidRequest", Type = "text", Culture = "zh", Value = "无效的请求。" },
            new() { Code = "Error.LoginRequired", Type = "text", Culture = "en", Value = "Login required." },
            new() { Code = "Error.LoginRequired", Type = "text", Culture = "vi", Value = "Yêu cầu đăng nhập." },
            new() { Code = "Error.LoginRequired", Type = "text", Culture = "zh", Value = "请先登录。" },
            new() { Code = "Error.AccessDenied", Type = "text", Culture = "en", Value = "Access denied." },
            new() { Code = "Error.AccessDenied", Type = "text", Culture = "vi", Value = "Truy cập bị từ chối." },
            new() { Code = "Error.AccessDenied", Type = "text", Culture = "zh", Value = "访问被拒绝。" },
            new() { Code = "Error.NotFound", Type = "text", Culture = "en", Value = "Resource not found." },
            new() { Code = "Error.NotFound", Type = "text", Culture = "vi", Value = "Không tìm thấy tài nguyên." },
            new() { Code = "Error.NotFound", Type = "text", Culture = "zh", Value = "未找到资源。" },
            new() { Code = "Error.MethodNotAllowed", Type = "text", Culture = "en", Value = "Method not allowed." },
            new() { Code = "Error.MethodNotAllowed", Type = "text", Culture = "vi", Value = "Phương thức không được phép." },
            new() { Code = "Error.MethodNotAllowed", Type = "text", Culture = "zh", Value = "不允许使用此请求方法。" },
            new() { Code = "Error.TooManyRequests", Type = "text", Culture = "en", Value = "Too many requests." },
            new() { Code = "Error.TooManyRequests", Type = "text", Culture = "vi", Value = "Quá nhiều yêu cầu." },
            new() { Code = "Error.TooManyRequests", Type = "text", Culture = "zh", Value = "请求过多。" },
            new() { Code = "Error.SystemError", Type = "text", Culture = "en", Value = "A system error occurred." },
            new() { Code = "Error.SystemError", Type = "text", Culture = "vi", Value = "Đã xảy ra lỗi hệ thống." },
            new() { Code = "Error.SystemError", Type = "text", Culture = "zh", Value = "发生系统错误。" },
            new() { Code = "Error.RequestFailed", Type = "text", Culture = "en", Value = "Request failed." },
            new() { Code = "Error.RequestFailed", Type = "text", Culture = "vi", Value = "Yêu cầu thất bại." },
            new() { Code = "Error.RequestFailed", Type = "text", Culture = "zh", Value = "请求失败。" },

            // Texts
            new() { Code = "Text.Actions", Type = "text", Culture = "en", Value = "Actions" },
            new() { Code = "Text.Actions", Type = "text", Culture = "vi", Value = "Thao tác" },
            new() { Code = "Text.Actions", Type = "text", Culture = "zh", Value = "操作" },
            new() { Code = "Text.Create", Type = "text", Culture = "en", Value = "Create" },
            new() { Code = "Text.Create", Type = "text", Culture = "vi", Value = "Tạo mới" },
            new() { Code = "Text.Create", Type = "text", Culture = "zh", Value = "创建" },
            new() { Code = "Text.Edit", Type = "text", Culture = "en", Value = "Edit" },
            new() { Code = "Text.Edit", Type = "text", Culture = "vi", Value = "Chỉnh sửa" },
            new() { Code = "Text.Edit", Type = "text", Culture = "zh", Value = "编辑" },
            new() { Code = "Text.Delete", Type = "text", Culture = "en", Value = "Delete" },
            new() { Code = "Text.Delete", Type = "text", Culture = "vi", Value = "Xóa" },
            new() { Code = "Text.Delete", Type = "text", Culture = "zh", Value = "删除" },
            new() { Code = "Text.Details", Type = "text", Culture = "en", Value = "Details" },
            new() { Code = "Text.Details", Type = "text", Culture = "vi", Value = "Chi tiết" },
            new() { Code = "Text.Details", Type = "text", Culture = "zh", Value = "详情" },
            new() { Code = "Text.Save", Type = "text", Culture = "en", Value = "Save" },
            new() { Code = "Text.Save", Type = "text", Culture = "vi", Value = "Lưu" },
            new() { Code = "Text.Save", Type = "text", Culture = "zh", Value = "保存" },
            new() { Code = "Text.Cancel", Type = "text", Culture = "en", Value = "Cancel" },
            new() { Code = "Text.Cancel", Type = "text", Culture = "vi", Value = "Hủy" },
            new() { Code = "Text.Cancel", Type = "text", Culture = "zh", Value = "取消" },
            new() { Code = "Text.Back", Type = "text", Culture = "en", Value = "Back" },
            new() { Code = "Text.Back", Type = "text", Culture = "vi", Value = "Quay lại" },
            new() { Code = "Text.Back", Type = "text", Culture = "zh", Value = "返回" },
            new() { Code = "Text.Search", Type = "text", Culture = "en", Value = "Search" },
            new() { Code = "Text.Search", Type = "text", Culture = "vi", Value = "Tìm kiếm" },
            new() { Code = "Text.Search", Type = "text", Culture = "zh", Value = "搜索" },
            new() { Code = "Text.Close", Type = "text", Culture = "en", Value = "Close" },
            new() { Code = "Text.Close", Type = "text", Culture = "vi", Value = "Đóng" },
            new() { Code = "Text.Close", Type = "text", Culture = "zh", Value = "关闭" },
            new() { Code = "Text.Login", Type = "text", Culture = "en", Value = "Login" },
            new() { Code = "Text.Login", Type = "text", Culture = "vi", Value = "Đăng nhập" },
            new() { Code = "Text.Login", Type = "text", Culture = "zh", Value = "登录" },
            new() { Code = "Text.Logout", Type = "text", Culture = "en", Value = "Logout" },
            new() { Code = "Text.Logout", Type = "text", Culture = "vi", Value = "Đăng xuất" },
            new() { Code = "Text.Logout", Type = "text", Culture = "zh", Value = "退出登录" },
            new() { Code = "Text.Captcha", Type = "text", Culture = "en", Value = "CAPTCHA" },
            new() { Code = "Text.Captcha", Type = "text", Culture = "vi", Value = "Mã xác minh" },
            new() { Code = "Text.Captcha", Type = "text", Culture = "zh", Value = "验证码" },
            new() { Code = "Text.PasswordUnchanged", Type = "text", Culture = "en", Value = "Leave blank to keep the current password." },
            new() { Code = "Text.PasswordUnchanged", Type = "text", Culture = "vi", Value = "Để trống nếu không thay đổi mật khẩu." },
            new() { Code = "Text.PasswordUnchanged", Type = "text", Culture = "zh", Value = "留空以保留当前密码。" },
            new() { Code = "Text.BackToHome", Type = "text", Culture = "en", Value = "Back to Home" },
            new() { Code = "Text.BackToHome", Type = "text", Culture = "vi", Value = "Về trang chủ" },
            new() { Code = "Text.BackToHome", Type = "text", Culture = "zh", Value = "返回首页" },
            new() { Code = "Text.CreateFolder", Type = "text", Culture = "en", Value = "Create Folder" },
            new() { Code = "Text.CreateFolder", Type = "text", Culture = "vi", Value = "Tạo thư mục" },
            new() { Code = "Text.CreateFolder", Type = "text", Culture = "zh", Value = "创建文件夹" },
            new() { Code = "Text.UploadFolder", Type = "text", Culture = "en", Value = "Upload Folder" },
            new() { Code = "Text.UploadFolder", Type = "text", Culture = "vi", Value = "Tải lên thư mục" },
            new() { Code = "Text.UploadFolder", Type = "text", Culture = "zh", Value = "上传文件夹" },
            new() { Code = "Text.UploadFile", Type = "text", Culture = "en", Value = "Upload File" },
            new() { Code = "Text.UploadFile", Type = "text", Culture = "vi", Value = "Tải lên tệp" },
            new() { Code = "Text.UploadFile", Type = "text", Culture = "zh", Value = "上传文件" },
            new() { Code = "Text.Rename", Type = "text", Culture = "en", Value = "Rename" },
            new() { Code = "Text.Rename", Type = "text", Culture = "vi", Value = "Đổi tên" },
            new() { Code = "Text.Rename", Type = "text", Culture = "zh", Value = "重命名" },
            new() { Code = "Text.Move", Type = "text", Culture = "en", Value = "Move" },
            new() { Code = "Text.Move", Type = "text", Culture = "vi", Value = "Di chuyển" },
            new() { Code = "Text.Move", Type = "text", Culture = "zh", Value = "移动" },
            // File.Delete.Title
            new() { Code = "File.Delete.Title", Type = "text", Culture = "en", Value = "Delete" },
            new() { Code = "File.Delete.Title", Type = "text", Culture = "vi", Value = "Xóa" },
            new() { Code = "File.Delete.Title", Type = "text", Culture = "zh", Value = "删除" },
            new() { Code = "File.Delete.Confirmation", Type = "text", Culture = "en", Value = "Are you sure you want to delete this file or folder and all its contents? This action cannot be undone." },
            new() { Code = "File.Delete.Confirmation", Type = "text", Culture = "vi", Value = "Bạn có chắc chắn muốn xóa tệp hoặc thư mục này và tất cả nội dung của nó không? Hành động này không thể hoàn tác." },
            new() { Code = "File.Delete.Confirmation", Type = "text", Culture = "zh", Value = "您确定要删除此文件或文件夹及其所有内容吗？此操作无法撤销。" },

            // Messages
            new() { Code = "Message.LogoutConfirmation", Type = "text", Culture = "en", Value = "Are you sure you want to log out?" },
            new() { Code = "Message.LogoutConfirmation", Type = "text", Culture = "vi", Value = "Bạn có chắc chắn muốn đăng xuất không?" },
            new() { Code = "Message.LogoutConfirmation", Type = "text", Culture = "zh", Value = "确定要退出登录吗？" },
            new() { Code = "Message.Welcome", Type = "text", Culture = "en", Value = "Welcome to the application!" },
            new() { Code = "Message.Welcome", Type = "text", Culture = "vi", Value = "Chào mừng bạn đến với ứng dụng!" },
            new() { Code = "Message.Welcome", Type = "text", Culture = "zh", Value = "欢迎使用本应用！" },
            new() { Code = "Message.Success", Type = "text", Culture = "en", Value = "Operation completed successfully." },
            new() { Code = "Message.Success", Type = "text", Culture = "vi", Value = "Thao tác thành công." },
            new() { Code = "Message.Success", Type = "text", Culture = "zh", Value = "操作成功。" },
            new() { Code = "Message.Failed", Type = "text", Culture = "en", Value = "Operation failed." },
            new() { Code = "Message.Failed", Type = "text", Culture = "vi", Value = "Thao tác thất bại." },
            new() { Code = "Message.Failed", Type = "text", Culture = "zh", Value = "操作失败。" },
            new() { Code = "Message.Required", Type = "text", Culture = "en", Value = "{0} is required." },
            new() { Code = "Message.Required", Type = "text", Culture = "vi", Value = "{0} là bắt buộc." },
            new() { Code = "Message.Required", Type = "text", Culture = "zh", Value = "{0}为必填项。" },
            new() { Code = "Message.DeleteConfirmation", Type = "text", Culture = "en", Value = "Are you sure you want to delete this item?" },
            new() { Code = "Message.DeleteConfirmation", Type = "text", Culture = "vi", Value = "Bạn có chắc chắn muốn xóa mục này không?" },
            new() { Code = "Message.DeleteConfirmation", Type = "text", Culture = "zh", Value = "确定要删除此项吗？" },
            new() { Code = "Message.ChangeLanguageConfirm", Type = "text", Culture = "en", Value = "The application will reload. Any unsaved data may be lost. Do you want to continue?" },
            new() { Code = "Message.ChangeLanguageConfirm", Type = "text", Culture = "vi", Value = "Ứng dụng sẽ được tải lại. Dữ liệu chưa lưu có thể bị mất. Bạn có muốn tiếp tục không?" },
            new() { Code = "Message.ChangeLanguageConfirm", Type = "text", Culture = "zh", Value = "应用程序将重新加载，未保存的数据可能会丢失。是否继续？" },

            // AppUser
            new() { Code = "AppUser.Id", Type = "text", Culture = "en", Value = "ID" },
            new() { Code = "AppUser.Id", Type = "text", Culture = "vi", Value = "ID" },
            new() { Code = "AppUser.Id", Type = "text", Culture = "zh", Value = "ID" },
            new() { Code = "AppUser.Username", Type = "text", Culture = "en", Value = "Username" },
            new() { Code = "AppUser.Username", Type = "text", Culture = "vi", Value = "Tên đăng nhập" },
            new() { Code = "AppUser.Username", Type = "text", Culture = "zh", Value = "用户名" },
            new() { Code = "AppUser.Password", Type = "text", Culture = "en", Value = "Password" },
            new() { Code = "AppUser.Password", Type = "text", Culture = "vi", Value = "Mật khẩu" },
            new() { Code = "AppUser.Password", Type = "text", Culture = "zh", Value = "密码" },
            new() { Code = "AppUser.Status", Type = "text", Culture = "en", Value = "Status" },
            new() { Code = "AppUser.Status", Type = "text", Culture = "vi", Value = "Trạng thái" },
            new() { Code = "AppUser.Status", Type = "text", Culture = "zh", Value = "状态" },
            new() { Code = "AppUser.Role", Type = "text", Culture = "en", Value = "Role" },
            new() { Code = "AppUser.Role", Type = "text", Culture = "vi", Value = "Vai trò" },
            new() { Code = "AppUser.Role", Type = "text", Culture = "zh", Value = "角色" },

            // AppUserRole
            new() { Code = "AppUserRole.User", Type = "text", Culture = "en", Value = "User" },
            new() { Code = "AppUserRole.User", Type = "text", Culture = "vi", Value = "Người dùng" },
            new() { Code = "AppUserRole.User", Type = "text", Culture = "zh", Value = "用户" },
            new() { Code = "AppUserRole.Administrator", Type = "text", Culture = "en", Value = "Administrator" },
            new() { Code = "AppUserRole.Administrator", Type = "text", Culture = "vi", Value = "Quản trị viên" },
            new() { Code = "AppUserRole.Administrator", Type = "text", Culture = "zh", Value = "管理员" },
            new() { Code = "AppUserRole.Unknown", Type = "text", Culture = "en", Value = "Unknown" },
            new() { Code = "AppUserRole.Unknown", Type = "text", Culture = "vi", Value = "Không xác định" },
            new() { Code = "AppUserRole.Unknown", Type = "text", Culture = "zh", Value = "未知" },

            // AppUserStatus
            new() { Code = "AppUserStatus.Inactive", Type = "text", Culture = "en", Value = "Inactive" },
            new() { Code = "AppUserStatus.Inactive", Type = "text", Culture = "vi", Value = "Không hoạt động" },
            new() { Code = "AppUserStatus.Inactive", Type = "text", Culture = "zh", Value = "停用" },
            new() { Code = "AppUserStatus.Active", Type = "text", Culture = "en", Value = "Active" },
            new() { Code = "AppUserStatus.Active", Type = "text", Culture = "vi", Value = "Hoạt động" },
            new() { Code = "AppUserStatus.Active", Type = "text", Culture = "zh", Value = "启用" },
            new() { Code = "AppUserStatus.Unknown", Type = "text", Culture = "en", Value = "Unknown" },
            new() { Code = "AppUserStatus.Unknown", Type = "text", Culture = "vi", Value = "Không xác định" },
            new() { Code = "AppUserStatus.Unknown", Type = "text", Culture = "zh", Value = "未知" },

            //AppResource
            new() { Code = "AppResource.Id", Type = "text", Culture = "en", Value = "ID" },
            new() { Code = "AppResource.Id", Type = "text", Culture = "vi", Value = "ID" },
            new() { Code = "AppResource.Id", Type = "text", Culture = "zh", Value = "ID" },
            new() { Code = "AppResource.Code", Type = "text", Culture = "en", Value = "Code" },
            new() { Code = "AppResource.Code", Type = "text", Culture = "vi", Value = "Mã" },
            new() { Code = "AppResource.Code", Type = "text", Culture = "zh", Value = "代码" },
            new() { Code = "AppResource.Culture", Type = "text", Culture = "en", Value = "Culture" },
            new() { Code = "AppResource.Culture", Type = "text", Culture = "vi", Value = "Ngôn ngữ" },
            new() { Code = "AppResource.Culture", Type = "text", Culture = "zh", Value = "语言" },
            new() { Code = "AppResource.Value", Type = "text", Culture = "en", Value = "Value" },
            new() { Code = "AppResource.Value", Type = "text", Culture = "vi", Value = "Giá trị" },
            new() { Code = "AppResource.Value", Type = "text", Culture = "zh", Value = "值" },
            new() { Code = "AppResource.Type", Type = "text", Culture = "en", Value = "Type" },
            new() { Code = "AppResource.Type", Type = "text", Culture = "vi", Value = "Loại" },
            new() { Code = "AppResource.Type", Type = "text", Culture = "zh", Value = "类型" },
            new () { Code = "AppResource.Protected", Type = "text", Culture = "en", Value = "Protected" },
            new () { Code = "AppResource.Protected", Type = "text", Culture = "vi", Value = "Bảo vệ" },
            new () { Code = "AppResource.Protected", Type = "text", Culture = "zh", Value = "受保护" },

            // AppResourceProtected
            new() { Code = "AppResourceProtected.Yes", Type = "text", Culture = "en", Value = "Yes" },
            new() { Code = "AppResourceProtected.Yes", Type = "text", Culture = "vi", Value = "Có" },
            new() { Code = "AppResourceProtected.Yes", Type = "text", Culture = "zh", Value = "是" },
            new() { Code = "AppResourceProtected.No", Type = "text", Culture = "en", Value = "No" },
            new() { Code = "AppResourceProtected.No", Type = "text", Culture = "vi", Value = "Không" },
            new() { Code = "AppResourceProtected.No", Type = "text", Culture = "zh", Value = "否" },

            // AppFile
            new() { Code = "AppFile.Name", Type = "text", Culture = "en", Value = "Name" },
            new() { Code = "AppFile.Name", Type = "text", Culture = "vi", Value = "Tên" },
            new() { Code = "AppFile.Name", Type = "text", Culture = "zh", Value = "名称" },
            new() { Code = "AppFile.Size", Type = "text", Culture = "en", Value = "Size" },
            new() { Code = "AppFile.Size", Type = "text", Culture = "vi", Value = "Kích thước" },
            new() { Code = "AppFile.Size", Type = "text", Culture = "zh", Value = "大小" }
        };

        foreach (var item in defaults)
        {
            item.Protected = true;

            if (existingResources.Data.Any(x =>
            string.Equals(x.Code, item.Code, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.Culture, item.Culture, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogInformation("Resource '{Code}' ({Culture}) already exists. Skipping creation.", item.Code, item.Culture);
                continue;
            }

            var created = await _core.CreateResourceAsync(item);

            if (!created.Success)
            {
                _logger.LogError("Failed to create resource '{Code}'", item.Code);
                foreach (var error in created.Messages)
                {
                    _logger.LogError("Error: {Error}", error);
                }

                return false;
            }

            _logger.LogInformation("Created resource: {Code}", item.Code);
        }

        return true;
    }
    #endregion

    #region Users
    public async Task<bool> InitiateUsersAsync()
    {
        var existingUsers = await _core.GetUsersAsync();

        if (!existingUsers.Success)
        {
            _logger.LogError("Failed to retrieve existing users.");

            foreach (var error in existingUsers.Messages)
            {
                _logger.LogError("Error: {Error}", error);
            }

            return false;
        }

        var administrator = existingUsers.Data?
            .FirstOrDefault(x => x.Role == 1);

        // Update existing administrator.
        if (administrator != null)
        {
            if (administrator.Status == 1)
            {
                _logger.LogInformation(
                    "Administrator account is already active. Skipping update.");

                return true;
            }

            administrator.Status = 1;
            administrator.Password = string.Empty;

            var updated = await _core.UpdateUserAsync(administrator);

            if (!updated.Success)
            {
                _logger.LogError("Failed to update administrator account.");

                foreach (var error in updated.Messages)
                {
                    _logger.LogError("Error: {Error}", error);
                }

                return false;
            }

            _logger.LogInformation("Administrator account updated.");

            return true;
        }

        // Create new administrator.
        var newAdministrator = new AppUserModel
        {
            Username = "administrator",
            Password = "12345678",
            Status = 1,
            Role = 1
        };

        var created = await _core.CreateUserAsync(newAdministrator);

        if (!created.Success)
        {
            _logger.LogError("Failed to create administrator account.");

            foreach (var error in created.Messages)
            {
                _logger.LogError("Error: {Error}", error);
            }

            return false;
        }

        _logger.LogInformation("Administrator account created.");

        return true;
    }

    #endregion
}
