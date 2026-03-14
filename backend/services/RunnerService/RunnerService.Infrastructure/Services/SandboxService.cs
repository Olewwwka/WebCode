using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RunnerService.Core.Abstractions;
using RunnerService.Core.Enums;
using System.Text;

namespace RunnerService.Infrastructure.Services;

public class SandboxServiceOptions
{
    public const string SectionName = "Sandbox";
    public string BasePath { get; set; } = "/tmp/devcloud/sandbox";
    public bool PersistArtifacts { get; set; } = false;
    public int CleanupIntervalMinutes { get; set; } = 60;
}

public class SandboxService : ISandboxService
{
    private readonly ILogger<SandboxService> _logger;
    private readonly SandboxServiceOptions _options;

    public SandboxService(
        IOptions<SandboxServiceOptions> options,
        ILogger<SandboxService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public string GetSandboxPath(Guid jobId)
    {


        var basePath = _options.BasePath;



        if (Environment.OSVersion.Platform == PlatformID.Win32NT || 
            Environment.OSVersion.Platform == PlatformID.Win32Windows)
        {


            if (basePath.StartsWith("/tmp"))
            {
                basePath = basePath.Replace("/tmp", "C:\\tmp").Replace('/', '\\');
            }
        }

        var path = Path.Combine(basePath, jobId.ToString("N"));
        return path;
    }

    public string GetKubernetesSandboxPath(Guid jobId)
    {

        var basePath = _options.BasePath;
        if (basePath.StartsWith("C:\\") || basePath.StartsWith("c:\\"))
        {

            basePath = basePath.Replace("C:\\", "/tmp/").Replace("c:\\", "/tmp/").Replace('\\', '/');
        }
        var path = Path.Combine(basePath, jobId.ToString("N"));
        return NormalizePath(path);
    }

    private string NormalizePath(string path)
    {

        return path.Replace('\\', '/');
    }

    public async Task<string> CreateSandboxAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var sandboxPath = GetSandboxPath(jobId);

        _logger.LogInformation("Creating sandbox directory: {SandboxPath}", sandboxPath);

        try
        {
            if (Directory.Exists(sandboxPath))
            {
                _logger.LogWarning("Sandbox directory already exists: {SandboxPath}, cleaning up", sandboxPath);
                Directory.Delete(sandboxPath, recursive: true);
            }

            Directory.CreateDirectory(sandboxPath);


            if (Environment.OSVersion.Platform == PlatformID.Unix || 
                Environment.OSVersion.Platform == PlatformID.MacOSX)
            {

                var process = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "chmod",
                        Arguments = $"-R u+rwX \"{sandboxPath}\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                await process.WaitForExitAsync(cancellationToken);
            }

            _logger.LogInformation("Sandbox directory created: {SandboxPath}", sandboxPath);
            return sandboxPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create sandbox directory: {SandboxPath}", sandboxPath);
            throw;
        }
    }

    public async Task LoadProjectFilesAsync(
        string sandboxPath,
        Guid projectId,
        Func<ProjectFile, Task<string>> getFileContentAsync,
        IEnumerable<ProjectFile> projectFiles,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Loading {Count} files into sandbox: {SandboxPath}", 
            projectFiles.Count(), sandboxPath);

        var filesList = projectFiles
            .Where(f => !string.IsNullOrWhiteSpace(f.FilePath) && f.FileType != "directory")
            .ToList();

        _logger.LogInformation("Files to load: {Files}", 
            string.Join(", ", filesList.Select(f => f.FilePath)));

        var directoriesCreated = new HashSet<string>();
        var failedFiles = new List<string>();

        foreach (var file in filesList)
        {
            try
            {
                var normalizedPath = file.FilePath.Replace('\\', '/');
                var fullPath = NormalizePath(Path.Combine(sandboxPath, normalizedPath));
                var directory = NormalizePath(Path.GetDirectoryName(fullPath) ?? "");

                if (!string.IsNullOrEmpty(directory) && !directoriesCreated.Contains(directory))
                {
                    Directory.CreateDirectory(directory);
                    directoriesCreated.Add(directory);
                }

                var content = await getFileContentAsync(file);

                await File.WriteAllTextAsync(fullPath, content, new UTF8Encoding(false), cancellationToken);

                _logger.LogDebug("Loaded file: {FilePath} ({Size} bytes)", 
                    normalizedPath, Encoding.UTF8.GetByteCount(content));
            }
            catch (Exception ex)
            {
                failedFiles.Add(file.FilePath);
                _logger.LogWarning(ex, "Failed to load file {FilePath} into sandbox", file.FilePath);
            }
        }

        if (failedFiles.Any())
        {
            _logger.LogWarning("Failed to load {Count} files: {Files}", 
                failedFiles.Count, string.Join(", ", failedFiles));

            if (failedFiles.Count > filesList.Count / 2)
            {
                throw new Core.Exceptions.ExecutionException(
                    $"Failed to load more than half of the files ({failedFiles.Count}/{filesList.Count})");
            }
        }

        _logger.LogInformation("Loaded {Count} files into sandbox: {SandboxPath}", 
            filesList.Count - failedFiles.Count, sandboxPath);
    }

    public async Task CreateRunnerMetaAsync(
        string sandboxPath,
        ExecutionLanguage language,
        string? entryPoint,
        string? command,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        var metaPath = NormalizePath(Path.Combine(sandboxPath, ".runner-meta"));

        var metaContent = new StringBuilder();
        metaContent.AppendLine($"language={language.ToString().ToLowerInvariant()}");
        if (!string.IsNullOrEmpty(entryPoint))
        {
            metaContent.AppendLine($"entry={entryPoint}");
        }
        if (!string.IsNullOrEmpty(command))
        {
            metaContent.AppendLine($"command={command}");
        }
        metaContent.AppendLine($"timeout={timeoutSeconds}");


        await File.WriteAllTextAsync(metaPath, metaContent.ToString(), new UTF8Encoding(false), cancellationToken);

        _logger.LogInformation("Created .runner-meta file: {MetaPath}", metaPath);
    }

    public async Task CopyRunScriptAsync(string sandboxPath, CancellationToken cancellationToken = default)
    {


        await CreateInlineRunScriptAsync(sandboxPath, cancellationToken);
    }

    private async Task CreateInlineRunScriptAsync(string sandboxPath, CancellationToken cancellationToken)
    {

        var runScriptContent = GetEmbeddedRunScript();


        runScriptContent = runScriptContent.Replace("\r\n", "\n").Replace("\r", "\n");
        var runScriptDest = NormalizePath(Path.Combine(sandboxPath, "run.sh"));

        await File.WriteAllTextAsync(runScriptDest, runScriptContent, new UTF8Encoding(false), cancellationToken);


        if (Environment.OSVersion.Platform == PlatformID.Unix || 
            Environment.OSVersion.Platform == PlatformID.MacOSX)
        {
            var process = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "chmod",
                    Arguments = $"755 \"{runScriptDest}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };
            process.Start();
            await process.WaitForExitAsync(cancellationToken);
        }

        _logger.LogInformation("Created inline run.sh script in sandbox: {RunScriptDest}", runScriptDest);
    }

    private static System.Diagnostics.Process? _minikubeMountProcess;
    private static readonly object _mountLock = new object();

    public async Task SyncSandboxToMinikubeAsync(string sandboxPath, CancellationToken cancellationToken = default)
    {





        var baseSandboxPath = _options.BasePath;


        if (Environment.OSVersion.Platform == PlatformID.Win32NT || 
            Environment.OSVersion.Platform == PlatformID.Win32Windows)
        {

            if (baseSandboxPath.StartsWith("/tmp"))
            {
                baseSandboxPath = baseSandboxPath.Replace("/tmp", "C:/tmp").Replace("/", "\\");
            }

            else if (!baseSandboxPath.Contains(":"))
            {
                baseSandboxPath = Path.Combine("C:", baseSandboxPath.Replace("/", "\\"));
            }
        }

        _logger.LogInformation("Ensuring minikube mount for sandbox base path: {BasePath}", baseSandboxPath);

        try
        {

            bool shouldStartMount = false;
            lock (_mountLock)
            {
                if (_minikubeMountProcess == null || _minikubeMountProcess.HasExited)
                {
                    shouldStartMount = true;
                }
                else
                {
                    _logger.LogDebug("minikube mount is already running");
                }
            }

            if (shouldStartMount)
            {


                var mountPath = $"{baseSandboxPath}:/tmp/devcloud/sandbox";
                _logger.LogInformation("Starting minikube mount: {MountPath}", mountPath);

                System.Diagnostics.Process mountProcess;
                lock (_mountLock)
                {
                    mountProcess = new System.Diagnostics.Process
                    {
                        StartInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "minikube",
                            Arguments = $"mount {mountPath}",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        },
                        EnableRaisingEvents = true
                    };

                    mountProcess.Exited += (sender, e) =>
                    {
                        _logger.LogWarning("minikube mount process exited with code {ExitCode}", 
                            mountProcess.ExitCode);
                    };

                    mountProcess.Start();
                    _minikubeMountProcess = mountProcess;
                }


                await Task.Delay(2000, cancellationToken);

                _logger.LogInformation("minikube mount started successfully");
            }

            var normalizedPath = NormalizePath(sandboxPath);
            var runScriptPath = NormalizePath(Path.Combine(normalizedPath, "run.sh"));
            var chmodCmd = $"sudo chmod +x {runScriptPath} 2>/dev/null || true";
            var chmodProcess = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "minikube",
                    Arguments = $"ssh -- {chmodCmd}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };
            chmodProcess.Start();
            await chmodProcess.WaitForExitAsync(cancellationToken);

            _logger.LogInformation("Sandbox synced to Minikube via mount: {SandboxPath}", normalizedPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during sync sandbox to Minikube via mount: {SandboxPath}", sandboxPath);
        }
    }

    private static string GetEmbeddedRunScript()
    {
        return @"#!/bin/bash
        set -eu

        log() {
            echo ""[$(date +'%Y-%m-%d %H:%M:%S')] $*"" >&2
        }

        read_meta() {
            local key=$1
            if [ -f /tmp/workspace/.runner-meta ]; then
                # Читаем значение и удаляем пробелы и переводы строк
                grep ""^${key}="" /tmp/workspace/.runner-meta | cut -d'=' -f2- | tr -d '\r\n ' || echo """"
            else
                echo """"
            fi
        }

        LANGUAGE=$(read_meta ""language"")
        ENTRY=$(read_meta ""entry"")
        COMMAND=$(read_meta ""command"")
        TIMEOUT=$(read_meta ""timeout"")

        # Нормализуем язык из метаданных (убираем пробелы и приводим к нижнему регистру)
        if [ -n ""$LANGUAGE"" ]; then
            LANGUAGE=$(echo ""$LANGUAGE"" | tr '[:upper:]' '[:lower:]' | tr -d '\r\n ')
            log ""Language from metadata: $LANGUAGE""
        fi

        if [ -z ""$LANGUAGE"" ]; then
            log ""No language in metadata, detecting from files...""
            # Определяем язык по приоритету: сначала специфичные файлы, потом общие
            if ls *.csproj 2>/dev/null | head -1 > /dev/null || ls *.sln 2>/dev/null | head -1 > /dev/null; then
                LANGUAGE=""csharp""
            elif [ -f ""requirements.txt"" ] || [ -f ""pyproject.toml"" ] || ls *.py 2>/dev/null | head -1 > /dev/null; then
                LANGUAGE=""python""
            elif [ -f ""pom.xml"" ] || [ -f ""build.gradle"" ] || ls *.java 2>/dev/null | head -1 > /dev/null; then
                LANGUAGE=""java""
            elif [ -f ""go.mod"" ] || ls *.go 2>/dev/null | head -1 > /dev/null; then
                LANGUAGE=""go""
            elif [ -f ""Cargo.toml"" ] || ls *.rs 2>/dev/null | head -1 > /dev/null; then
                LANGUAGE=""rust""
            elif ls *.cpp 2>/dev/null | head -1 > /dev/null || ls *.c 2>/dev/null | head -1 > /dev/null; then
                LANGUAGE=""cpp""
            elif [ -f ""package.json"" ]; then
                LANGUAGE=""nodejs""
            else
                log ""ERROR: Cannot determine language. No known project files found.""
                exit 1
            fi
        fi

        log ""Detected language: $LANGUAGE""

        TIMEOUT=${TIMEOUT:-30}
        TIMEOUT_CMD=""timeout ${TIMEOUT}s""

        log ""Using timeout: ${TIMEOUT}s""

        cd /tmp/workspace || exit 1

        run_with_timeout() {
            local cmd=$1
            log ""Executing: $cmd""
            if eval ""$TIMEOUT_CMD $cmd""; then
                log ""Command completed successfully""
                return 0
            else
                local exit_code=$?
                if [ $exit_code -eq 124 ]; then
                    log ""ERROR: Command timed out after ${TIMEOUT}s""
                    exit 124
                else
                    log ""ERROR: Command failed with exit code $exit_code""
                    exit $exit_code
                fi
            fi
        }

        LANGUAGE=$(echo ""$LANGUAGE"" | tr '[:upper:]' '[:lower:]')
        case ""$LANGUAGE"" in
            csharp|dotnet|cs)
                log ""=== .NET Project ==="" 

                # Логируем все найденные .cs файлы для отладки
                log ""Found .cs files:""
                find . -name ""*.cs"" -type f 2>/dev/null | while read -r csfile; do
                    log ""  - $csfile""
                done || log ""  (no .cs files found)""

                # Проверяем наличие .csproj
                if ! ls *.csproj 2>/dev/null | head -1 > /dev/null; then
                    log ""No .csproj found, creating minimal project...""
                    cat > App.csproj << 'EOF'
<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net7.0</TargetFramework>
    <Nullable>enable</Nullable>
    <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
  </PropertyGroup>
  <ItemGroup>
    <!-- Автоматически включаются все .cs файлы в проекте и подпапках -->
    <Compile Include=""**/*.cs"" />
  </ItemGroup>
</Project>
EOF
                    # Если есть Program.cs, используем его, иначе создаем минимальный
                    if [ ! -f ""Program.cs"" ]; then
                        cat > Program.cs << 'EOF'
using System;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine(""Hello, World!"");
    }
}
EOF
                    fi
                fi

                # Гарантируем, что каталоги сборки доступны для записи
                mkdir -p obj bin
                chmod -R 777 obj bin 2>/dev/null || true

                log ""Restoring dependencies...""
                run_with_timeout ""dotnet restore"" || {
                    log ""WARNING: dotnet restore failed, continuing anyway...""
                }

                log ""Building project...""
                run_with_timeout ""dotnet build --no-restore -c Release"" || {
                    log ""ERROR: Build failed""
                    exit 1
                }

                DLL_FILE=$(find bin/Release -name ""*.dll"" -type f | head -1)
                if [ -z ""$DLL_FILE"" ]; then
                    log ""ERROR: DLL file not found in bin/Release""
                    exit 1
                fi
                log ""Found DLL: $DLL_FILE""

                if [ -n ""$COMMAND"" ]; then
                    log ""Running custom command: $COMMAND""
                    run_with_timeout ""$COMMAND""
                elif [ -n ""$ENTRY"" ]; then
                    log ""Running entry point: $ENTRY""
                    if [ ""${ENTRY##*.}"" = ""csproj"" ]; then
                        run_with_timeout ""dotnet run --no-build -c Release --project $ENTRY""
                    elif [ ""${ENTRY##*.}"" = ""dll"" ]; then
                        run_with_timeout ""dotnet $ENTRY""
                    else
                        log ""Entry point $ENTRY is a source file, running compiled DLL...""
                        run_with_timeout ""dotnet $DLL_FILE""
                    fi
                else
                    log ""Running project...""
                    run_with_timeout ""dotnet $DLL_FILE""
                fi
                ;;

            nodejs|node)
                log ""=== Node.js Project ===""

                # Проверяем наличие package.json
                if [ ! -f ""package.json"" ]; then
                    log ""No package.json found, creating minimal package.json...""
                    cat > package.json << 'EOF'
{
  ""name"": ""app"",
  ""version"": ""1.0.0"",
  ""type"": ""module"",
  ""scripts"": {
    ""start"": ""node index.js""
  }
}
EOF
                    # Если нет entry файла, создаем минимальный
                    if [ ! -f ""index.js"" ] && [ ! -f ""main.js"" ]; then
                        cat > index.js << 'EOF'
console.log(""Hello, World!"");
EOF
                    fi
                fi

                # Устанавливаем зависимости
                log ""Installing dependencies...""
                run_with_timeout ""npm install --no-audit --no-fund"" || {
                    log ""ERROR: npm install failed""
                    exit 1
                }

                # Запускаем
                if [ -n ""$COMMAND"" ]; then
                    log ""Running custom command: $COMMAND""
                    run_with_timeout ""$COMMAND""
                elif [ -n ""$ENTRY"" ]; then
                    log ""Running entry point: $ENTRY""
                    run_with_timeout ""node $ENTRY""
                elif npm run | grep -q ""start""; then
                    log ""Running npm start...""
                    run_with_timeout ""npm start""
                else
                    # Пытаемся найти entry файл
                    ENTRY_FILE=""""
                    [ -f ""index.js"" ] && ENTRY_FILE=""index.js""
                    [ -f ""main.js"" ] && ENTRY_FILE=""main.js""
                    [ -f ""app.js"" ] && ENTRY_FILE=""app.js""

                    if [ -n ""$ENTRY_FILE"" ]; then
                        log ""Running $ENTRY_FILE...""
                        run_with_timeout ""node $ENTRY_FILE""
                    else
                        log ""ERROR: No entry point found""
                        exit 1
                    fi
                fi
                ;;

            python)
                log ""=== Python Project ===""

                # Устанавливаем зависимости если есть requirements.txt или pyproject.toml
                if [ -f ""requirements.txt"" ]; then
                    log ""Installing dependencies from requirements.txt...""
                    run_with_timeout ""pip install --no-cache-dir -r requirements.txt"" || {
                        log ""ERROR: pip install failed""
                        exit 1
                    }
                elif [ -f ""pyproject.toml"" ]; then
                    log ""Installing dependencies from pyproject.toml...""
                    run_with_timeout ""pip install --no-cache-dir -e ."" || {
                        log ""WARNING: pip install failed, trying without -e flag...""
                        run_with_timeout ""pip install --no-cache-dir ."" || {
                            log ""ERROR: pip install failed""
                            exit 1
                        }
                    }
                fi

                # Запускаем
                if [ -n ""$COMMAND"" ]; then
                    log ""Running custom command: $COMMAND""
                    run_with_timeout ""$COMMAND""
                elif [ -n ""$ENTRY"" ]; then
                    log ""Running entry point: $ENTRY""
                    run_with_timeout ""python3 $ENTRY""
                else
                    # Пытаемся найти entry файл
                    ENTRY_FILE=""""
                    [ -f ""main.py"" ] && ENTRY_FILE=""main.py""
                    [ -f ""app.py"" ] && ENTRY_FILE=""app.py""
                    [ -f ""__main__.py"" ] && ENTRY_FILE=""__main__.py""

                    if [ -n ""$ENTRY_FILE"" ]; then
                        log ""Running $ENTRY_FILE...""
                        run_with_timeout ""python3 $ENTRY_FILE""
                    else
                        # Запускаем первый .py файл
                        FIRST_PY=$(ls *.py 2>/dev/null | head -1)
                        if [ -n ""$FIRST_PY"" ]; then
                            log ""Running $FIRST_PY...""
                            run_with_timeout ""python3 $FIRST_PY""
                        else
                            log ""ERROR: No Python entry point found""
                            exit 1
                        fi
                    fi
                fi
                ;;

            java)
                log ""=== Java Project ===""

                # Проверяем наличие pom.xml или build.gradle
                if [ -f ""pom.xml"" ]; then
                    log ""Maven project detected""
                    # Устанавливаем зависимости
                    log ""Resolving dependencies...""
                    run_with_timeout ""mvn dependency:resolve"" || {
                        log ""WARNING: mvn dependency:resolve failed, continuing...""
                    }

                    # Собираем проект
                    log ""Building project...""
                    run_with_timeout ""mvn package -DskipTests"" || {
                        log ""ERROR: mvn package failed""
                        exit 1
                    }

                    # Запускаем
                    if [ -n ""$COMMAND"" ]; then
                        log ""Running custom command: $COMMAND""
                        run_with_timeout ""$COMMAND""
                    else
                        # Ищем jar файл в target
                        JAR_FILE=$(find target -name ""*.jar"" -not -name ""*-sources.jar"" -not -name ""*-javadoc.jar"" | head -1)
                        if [ -n ""$JAR_FILE"" ]; then
                            log ""Running JAR: $JAR_FILE""
                            run_with_timeout ""java -jar $JAR_FILE""
                        else
                            log ""ERROR: No JAR file found in target/""
                            exit 1
                        fi
                    fi
                elif [ -f ""build.gradle"" ] || [ -f ""build.gradle.kts"" ]; then
                    log ""Gradle project detected""
                    log ""ERROR: Gradle support not fully implemented""
                    exit 1
                else
                    # Простая компиляция Java файлов
                    log ""Simple Java project detected""
                    log ""Compiling Java files...""
                    run_with_timeout ""javac *.java"" || {
                        log ""ERROR: javac failed""
                        exit 1
                    }

                    # Запускаем
                    if [ -n ""$ENTRY"" ]; then
                        MAIN_CLASS=$(basename ""$ENTRY"" .java)
                    else
                        # Ищем класс с main методом
                        MAIN_CLASS=$(grep -l ""public static void main"" *.java 2>/dev/null | head -1 | sed 's/\.java$//')
                    fi

                    if [ -n ""$MAIN_CLASS"" ]; then
                        log ""Running main class: $MAIN_CLASS""
                        run_with_timeout ""java $MAIN_CLASS""
                    else
                        log ""ERROR: No main class found""
                        exit 1
                    fi
                fi
                ;;

            go)
                log ""=== Go Project ===""

                # Настраиваем кеши в доступной директории (по умолчанию /.cache недоступен)
                export XDG_CACHE_HOME=""/tmp/workspace/.cache""
                export GOCACHE=""$XDG_CACHE_HOME/go-build""
                export GOMODCACHE=""$XDG_CACHE_HOME/go-mod""
                mkdir -p ""$GOCACHE"" ""$GOMODCACHE""
                chmod -R 777 ""$XDG_CACHE_HOME"" 2>/dev/null || true

                # Устанавливаем зависимости
                if [ -f ""go.mod"" ]; then
                    log ""Installing dependencies...""
                    run_with_timeout ""go mod download"" || {
                        log ""WARNING: go mod download failed, continuing...""
                    }
                fi

                # Запускаем
                if [ -n ""$COMMAND"" ]; then
                    log ""Running custom command: $COMMAND""
                    run_with_timeout ""$COMMAND""
                elif [ -n ""$ENTRY"" ]; then
                    log ""Running entry point: $ENTRY""
                    run_with_timeout ""go run $ENTRY""
                else
                    log ""Running Go project...""
                    run_with_timeout ""go run *.go""
                fi
                ;;

            rust)
                log ""=== Rust Project ===""

                # Проверяем наличие Cargo.toml
                if [ ! -f ""Cargo.toml"" ]; then
                    log ""ERROR: Cargo.toml not found""
                    exit 1
                fi

                # Собираем зависимости
                log ""Building dependencies...""
                run_with_timeout ""cargo build --dependencies-only"" || {
                    log ""WARNING: cargo build --dependencies-only failed, continuing...""
                }

                # Запускаем
                if [ -n ""$COMMAND"" ]; then
                    log ""Running custom command: $COMMAND""
                    run_with_timeout ""$COMMAND""
                else
                    log ""Running Rust project...""
                    run_with_timeout ""cargo run""
                fi
                ;;

            cpp|c++|cplusplus)
                log ""=== C++ Project ===""

                # Компилируем
                log ""Compiling C++ files...""
                run_with_timeout ""g++ -std=c++17 -o app *.cpp *.c 2>&1"" || {
                    log ""ERROR: Compilation failed""
                    exit 1
                }

                # Запускаем
                log ""Running C++ application...""
                run_with_timeout ""./app""
                ;;

            *)
                log ""ERROR: Unsupported language: $LANGUAGE""
                exit 1
                ;;
        esac

        log ""Execution completed successfully""
        exit 0
        ";
    }

    public async Task CleanupSandboxAsync(string sandboxPath, CancellationToken cancellationToken = default)
    {
        if (!_options.PersistArtifacts && Directory.Exists(sandboxPath))
        {
            _logger.LogInformation("Cleaning up sandbox: {SandboxPath}", sandboxPath);

            try
            {
                Directory.Delete(sandboxPath, recursive: true);
                _logger.LogInformation("Sandbox cleaned up: {SandboxPath}", sandboxPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to cleanup sandbox: {SandboxPath}", sandboxPath);
            }
        }
        else if (_options.PersistArtifacts)
        {
            _logger.LogDebug("Skipping cleanup, artifacts persistence enabled: {SandboxPath}", sandboxPath);
        }
    }
}

