using System.Text.Json;

namespace ScenarioValidation.Api.Services;

public sealed record ApplicationVersion(string Version, string ReleaseLabel);

public sealed class ApplicationVersionService(IWebHostEnvironment environment, IConfiguration configuration)
{
    public ApplicationVersion Get()
    {
        var version = configuration["Application:Version"];
        var label = configuration["Application:ReleaseLabel"];
        if (string.IsNullOrWhiteSpace(version) || string.IsNullOrWhiteSpace(label))
        {
            var root = new DirectoryInfo(environment.ContentRootPath);
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "README.md"))) root = root.Parent;
            var path = root is null ? null : Path.Combine(root.FullName, "app-version.json");
            if (path is not null && File.Exists(path))
            {
                var file = JsonSerializer.Deserialize<ApplicationVersion>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web));
                version ??= file?.Version;
                label ??= file?.ReleaseLabel;
            }
        }
        return new ApplicationVersion(version ?? "Development", label ?? "Local");
    }
}
