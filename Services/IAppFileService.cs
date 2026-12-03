using Microsoft.AspNetCore.Http;

namespace Application.Services;

public interface IAppFileService
{
    List<AppFileService.Item> List(string path);

    AppFileService.Item Get(string path);

    Task UploadAsync(
        string path,
        List<IFormFile> files,
        bool folder = false);

    void CreateFolder(string path, string name);

    void Rename(string path, string name);

    void Move(string path, string destination);

    void Delete(string path);

    bool IsImage(string? path);
}