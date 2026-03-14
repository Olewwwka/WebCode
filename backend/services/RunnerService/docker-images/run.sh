set -euo pipefail

log() {
    echo "[$(date +'%Y-%m-%d %H:%M:%S')] $*" >&2
}

read_meta() {
    local key=$1
    if [ -f /workspace/.runner-meta ]; then
        grep "^${key}=" /workspace/.runner-meta | cut -d'=' -f2- || echo ""
    else
        echo ""
    fi
}

LANGUAGE=$(read_meta "language")
ENTRY=$(read_meta "entry")
COMMAND=$(read_meta "command")
TIMEOUT=$(read_meta "timeout")

if [ -z "$LANGUAGE" ]; then
    if ls *.csproj 2>/dev/null | head -1 > /dev/null || ls *.sln 2>/dev/null | head -1 > /dev/null; then
        LANGUAGE="csharp"
    elif [ -f "requirements.txt" ] || [ -f "pyproject.toml" ] || ls *.py 2>/dev/null | head -1 > /dev/null; then
        LANGUAGE="python"
    elif [ -f "pom.xml" ] || [ -f "build.gradle" ] || ls *.java 2>/dev/null | head -1 > /dev/null; then
        LANGUAGE="java"
    elif [ -f "go.mod" ] || ls *.go 2>/dev/null | head -1 > /dev/null; then
        LANGUAGE="go"
    elif [ -f "Cargo.toml" ] || ls *.rs 2>/dev/null | head -1 > /dev/null; then
        LANGUAGE="rust"
    elif ls *.cpp 2>/dev/null | head -1 > /dev/null || ls *.c 2>/dev/null | head -1 > /dev/null; then
        LANGUAGE="cpp"
    elif [ -f "package.json" ]; then
        LANGUAGE="nodejs"
    else
        log "ERROR: Cannot determine language. No known project files found."
        exit 1
    fi
fi

log "Detected language: $LANGUAGE"

TIMEOUT=${TIMEOUT:-30}
TIMEOUT_CMD="timeout ${TIMEOUT}s"

log "Using timeout: ${TIMEOUT}s"

cd /workspace || exit 1

run_with_timeout() {
    local cmd=$1
    log "Executing: $cmd"
    if eval "$TIMEOUT_CMD $cmd"; then
        log "Command completed successfully"
        return 0
    else
        local exit_code=$?
        if [ $exit_code -eq 124 ]; then
            log "ERROR: Command timed out after ${TIMEOUT}s"
            exit 124
        else
            log "ERROR: Command failed with exit code $exit_code"
            exit $exit_code
        fi
    fi
}

LANGUAGE=$(echo "$LANGUAGE" | tr '[:upper:]' '[:lower:]')
case "$LANGUAGE" in
    csharp|dotnet|cs)
        log "=== .NET Project ==="
        
        if ! ls *.csproj 2>/dev/null | head -1 > /dev/null; then
            log "No .csproj found, creating minimal project..."
            cat > App.csproj << 'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net7.0</TargetFramework>
    <Nullable>enable</Nullable>
    <EnableDefaultCompileItems>true</EnableDefaultCompileItems>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="**/*.cs" />
  </ItemGroup>
</Project>
EOF
            if [ ! -f "Program.cs" ]; then
                cat > Program.cs << 'EOF'
using System;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Hello, PWS!!");
    }
}
EOF
            fi
        fi
        
        log "Restoring dependencies..."
        run_with_timeout "dotnet restore" || {
            log "WARNING: dotnet restore failed, continuing anyway..."
        }
        
        log "Building project..."
        run_with_timeout "dotnet build --no-restore -c Release" || {
            log "ERROR: Build failed"
            exit 1
        }
        
        if [ -n "$COMMAND" ]; then
            log "Running custom command: $COMMAND"
            run_with_timeout "$COMMAND"
        elif [ -n "$ENTRY" ]; then
            log "Running entry point: $ENTRY"
            run_with_timeout "dotnet run --no-build --project $ENTRY"
        else
            log "Running project..."
            run_with_timeout "dotnet run --no-build"
        fi
        ;;
        
    nodejs|node)
        log "=== Node.js Project ==="
        
        if [ ! -f "package.json" ]; then
            log "No package.json found, creating minimal package.json..."
            cat > package.json << 'EOF'
{
  "name": "app",
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "start": "node index.js"
  }
}
EOF
            if [ ! -f "index.js" ] && [ ! -f "main.js" ]; then
                cat > index.js << 'EOF'
console.log("Hello, World!");
EOF
            fi
        fi
        
        log "Installing dependencies..."
        run_with_timeout "npm install --no-audit --no-fund" || {
            log "ERROR: npm install failed"
            exit 1
        }
        
        if [ -n "$COMMAND" ]; then
            log "Running custom command: $COMMAND"
            run_with_timeout "$COMMAND"
        elif [ -n "$ENTRY" ]; then
            log "Running entry point: $ENTRY"
            run_with_timeout "node $ENTRY"
        elif npm run | grep -q "start"; then
            log "Running npm start..."
            run_with_timeout "npm start"
        else
            ENTRY_FILE=""
            [ -f "index.js" ] && ENTRY_FILE="index.js"
            [ -f "main.js" ] && ENTRY_FILE="main.js"
            [ -f "app.js" ] && ENTRY_FILE="app.js"
            
            if [ -n "$ENTRY_FILE" ]; then
                log "Running $ENTRY_FILE..."
                run_with_timeout "node $ENTRY_FILE"
            else
                log "ERROR: No entry point found"
                exit 1
            fi
        fi
        ;;
        
    python)
        log "=== Python Project ==="
        
        if [ -f "requirements.txt" ]; then
            log "Installing dependencies from requirements.txt..."
            run_with_timeout "pip install --no-cache-dir -r requirements.txt" || {
                log "ERROR: pip install failed"
                exit 1
            }
        elif [ -f "pyproject.toml" ]; then
            log "Installing dependencies from pyproject.toml..."
            run_with_timeout "pip install --no-cache-dir -e ." || {
                log "WARNING: pip install failed, trying without -e flag..."
                run_with_timeout "pip install --no-cache-dir ." || {
                    log "ERROR: pip install failed"
                    exit 1
                }
            }
        fi
        
        if [ -n "$COMMAND" ]; then
            log "Running custom command: $COMMAND"
            run_with_timeout "$COMMAND"
        elif [ -n "$ENTRY" ]; then
            log "Running entry point: $ENTRY"
            run_with_timeout "python3 $ENTRY"
        else
            ENTRY_FILE=""
            [ -f "main.py" ] && ENTRY_FILE="main.py"
            [ -f "app.py" ] && ENTRY_FILE="app.py"
            [ -f "__main__.py" ] && ENTRY_FILE="__main__.py"
            
            if [ -n "$ENTRY_FILE" ]; then
                log "Running $ENTRY_FILE..."
                run_with_timeout "python3 $ENTRY_FILE"
            else
                FIRST_PY=$(ls *.py 2>/dev/null | head -1)
                if [ -n "$FIRST_PY" ]; then
                    log "Running $FIRST_PY..."
                    run_with_timeout "python3 $FIRST_PY"
                else
                    log "ERROR: No Python entry point found"
                    exit 1
                fi
            fi
        fi
        ;;
        
    java)
        log "=== Java Project ==="
        
        if [ -f "pom.xml" ]; then
            log "Maven project detected"
            log "Resolving dependencies..."
            run_with_timeout "mvn dependency:resolve" || {
                log "WARNING: mvn dependency:resolve failed, continuing..."
            }
            
            log "Building project..."
            run_with_timeout "mvn package -DskipTests" || {
                log "ERROR: mvn package failed"
                exit 1
            }
            
            if [ -n "$COMMAND" ]; then
                log "Running custom command: $COMMAND"
                run_with_timeout "$COMMAND"
            else
                JAR_FILE=$(find target -name "*.jar" -not -name "*-sources.jar" -not -name "*-javadoc.jar" | head -1)
                if [ -n "$JAR_FILE" ]; then
                    log "Running JAR: $JAR_FILE"
                    run_with_timeout "java -jar $JAR_FILE"
                else
                    log "ERROR: No JAR file found in target/"
                    exit 1
                fi
            fi
        elif [ -f "build.gradle" ] || [ -f "build.gradle.kts" ]; then
            log "Gradle project detected"
            log "ERROR: Gradle support not fully implemented"
            exit 1
        else
            log "Simple Java project detected"
            log "Compiling Java files..."
            run_with_timeout "javac *.java" || {
                log "ERROR: javac failed"
                exit 1
            }
            
            if [ -n "$ENTRY" ]; then
                MAIN_CLASS=$(basename "$ENTRY" .java)
            else
                MAIN_CLASS=$(grep -l "public static void main" *.java 2>/dev/null | head -1 | sed 's/\.java$//')
            fi
            
            if [ -n "$MAIN_CLASS" ]; then
                log "Running main class: $MAIN_CLASS"
                run_with_timeout "java $MAIN_CLASS"
            else
                log "ERROR: No main class found"
                exit 1
            fi
        fi
        ;;
        
    go)
        log "=== Go Project ==="

        export XDG_CACHE_HOME="/tmp/workspace/.cache"
        export GOCACHE="$XDG_CACHE_HOME/go-build"
        export GOMODCACHE="$XDG_CACHE_HOME/go-mod"
        mkdir -p "$GOCACHE" "$GOMODCACHE"
        chmod -R 777 "$XDG_CACHE_HOME" 2>/dev/null || true
        
        if [ -f "go.mod" ]; then
            log "Installing dependencies..."
            run_with_timeout "go mod download" || {
                log "WARNING: go mod download failed, continuing..."
            }
        fi
        
        if [ -n "$COMMAND" ]; then
            log "Running custom command: $COMMAND"
            run_with_timeout "$COMMAND"
        elif [ -n "$ENTRY" ]; then
            log "Running entry point: $ENTRY"
            run_with_timeout "go run $ENTRY"
        else
            log "Running Go project..."
            run_with_timeout "go run *.go"
        fi
        ;;
        
    rust)
        log "=== Rust Project ==="
        
        if [ ! -f "Cargo.toml" ]; then
            log "ERROR: Cargo.toml not found"
            exit 1
        fi
        
        log "Building dependencies..."
        run_with_timeout "cargo build --dependencies-only" || {
            log "WARNING: cargo build --dependencies-only failed, continuing..."
        }
        
        if [ -n "$COMMAND" ]; then
            log "Running custom command: $COMMAND"
            run_with_timeout "$COMMAND"
        else
            log "Running Rust project..."
            run_with_timeout "cargo run"
        fi
        ;;
        
    cpp|c++|cplusplus)
        log "=== C++ Project ==="
        
        log "Compiling C++ files..."
        run_with_timeout "g++ -std=c++17 -o app *.cpp *.c 2>&1" || {
            log "ERROR: Compilation failed"
            exit 1
        }
        
        log "Running C++ application..."
        run_with_timeout "./app"
        ;;
        
    *)
        log "ERROR: Unsupported language: $LANGUAGE"
        exit 1
        ;;
esac

log "Execution completed successfully"
exit 0

