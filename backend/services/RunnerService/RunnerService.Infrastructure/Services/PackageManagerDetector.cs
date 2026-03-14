using RunnerService.Core.Abstractions;
using RunnerService.Core.Enums;

namespace RunnerService.Infrastructure.Services;

public class PackageManagerDetector : IPackageManagerDetector
{
    public PackageManagerInfo? DetectPackageManager(
        ExecutionLanguage language,
        IEnumerable<ProjectFile> projectFiles)
    {
        var files = projectFiles.ToList();
        var fileNames = files.Select(f => f.FileName.ToLowerInvariant()).ToHashSet();

        return language switch
        {
            ExecutionLanguage.NodeJs => DetectNodeJsPackageManager(files, fileNames),
            ExecutionLanguage.Python => DetectPythonPackageManager(files, fileNames),
            ExecutionLanguage.Java => DetectJavaPackageManager(files, fileNames),
            ExecutionLanguage.CSharp => DetectCSharpPackageManager(files, fileNames),
            ExecutionLanguage.Go => DetectGoPackageManager(files, fileNames),
            ExecutionLanguage.Rust => DetectRustPackageManager(files, fileNames),
            _ => null
        };
    }

    public string? GetInstallCommand(PackageManagerInfo packageManager)
    {
        return packageManager.InstallCommand;
    }

    private PackageManagerInfo? DetectNodeJsPackageManager(
        List<ProjectFile> files,
        HashSet<string> fileNames)
    {
        if (fileNames.Contains("package.json"))
        {
            var packageJson = files.FirstOrDefault(f => 
                f.FileName.Equals("package.json", StringComparison.OrdinalIgnoreCase));
            
            if (packageJson != null)
            {
                return new PackageManagerInfo
                {
                    Name = "npm",
                    ConfigFile = "package.json",
                    InstallCommand = "npm install"
                };
            }
        }

        if (fileNames.Contains("yarn.lock"))
        {
            return new PackageManagerInfo
            {
                Name = "yarn",
                ConfigFile = "yarn.lock",
                InstallCommand = "yarn install"
            };
        }

        if (fileNames.Contains("pnpm-lock.yaml"))
        {
            return new PackageManagerInfo
            {
                Name = "pnpm",
                ConfigFile = "pnpm-lock.yaml",
                InstallCommand = "pnpm install"
            };
        }

        return null;
    }

    private PackageManagerInfo? DetectPythonPackageManager(
        List<ProjectFile> files,
        HashSet<string> fileNames)
    {
        if (fileNames.Contains("requirements.txt"))
        {
            return new PackageManagerInfo
            {
                Name = "pip",
                ConfigFile = "requirements.txt",
                InstallCommand = "pip install -r requirements.txt"
            };
        }

        if (fileNames.Contains("pyproject.toml"))
        {
            return new PackageManagerInfo
            {
                Name = "pip",
                ConfigFile = "pyproject.toml",
                InstallCommand = "pip install -e ."
            };
        }

        if (fileNames.Contains("poetry.lock") || fileNames.Contains("pyproject.toml"))
        {
            return new PackageManagerInfo
            {
                Name = "poetry",
                ConfigFile = "pyproject.toml",
                InstallCommand = "poetry install"
            };
        }

        return null;
    }

    private PackageManagerInfo? DetectJavaPackageManager(
        List<ProjectFile> files,
        HashSet<string> fileNames)
    {
        if (fileNames.Contains("pom.xml"))
        {
            return new PackageManagerInfo
            {
                Name = "maven",
                ConfigFile = "pom.xml",
                InstallCommand = "mvn dependency:resolve"
            };
        }

        if (fileNames.Contains("build.gradle") || fileNames.Contains("build.gradle.kts"))
        {
            return new PackageManagerInfo
            {
                Name = "gradle",
                ConfigFile = "build.gradle",
                InstallCommand = "gradle dependencies"
            };
        }

        return null;
    }

    private PackageManagerInfo? DetectCSharpPackageManager(
        List<ProjectFile> files,
        HashSet<string> fileNames)
    {
        if (fileNames.Contains("*.csproj") || files.Any(f => f.FileName.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)))
        {
            var csprojFile = files.FirstOrDefault(f => 
                f.FileName.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase));
            
            if (csprojFile != null)
            {
                return new PackageManagerInfo
                {
                    Name = "dotnet",
                    ConfigFile = csprojFile.FileName,
                    InstallCommand = "dotnet restore"
                };
            }
        }

        return null;
    }

    private PackageManagerInfo? DetectGoPackageManager(
        List<ProjectFile> files,
        HashSet<string> fileNames)
    {
        if (fileNames.Contains("go.mod"))
        {
            return new PackageManagerInfo
            {
                Name = "go",
                ConfigFile = "go.mod",
                InstallCommand = "go mod download"
            };
        }

        return null;
    }

    private PackageManagerInfo? DetectRustPackageManager(
        List<ProjectFile> files,
        HashSet<string> fileNames)
    {
        if (fileNames.Contains("cargo.toml"))
        {
            return new PackageManagerInfo
            {
                Name = "cargo",
                ConfigFile = "Cargo.toml",
                InstallCommand = "cargo build --dependencies-only"
            };
        }

        return null;
    }
}

