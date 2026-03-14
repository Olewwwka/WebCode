using RunnerService.Core.Enums;

namespace RunnerService.Core.Abstractions;

public interface IPackageManagerDetector
{
    PackageManagerInfo? DetectPackageManager(
        ExecutionLanguage language,
        IEnumerable<ProjectFile> projectFiles);
    string? GetInstallCommand(PackageManagerInfo packageManager);
}

public class PackageManagerInfo
{
    public string Name { get; set; } = string.Empty; 
    public string ConfigFile { get; set; } = string.Empty; 
    public string InstallCommand { get; set; } = string.Empty; 
}

