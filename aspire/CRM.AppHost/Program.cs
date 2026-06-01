using System.Diagnostics;

// Ensure node/npm are on PATH before Aspire's RequiredCommandValidator runs.
// Child processes inherit the updated PATH automatically.
var nodeBinDir = FindNodeBinDir();
if (nodeBinDir is not null)
    Environment.SetEnvironmentVariable("PATH",
        $"{nodeBinDir}{Path.PathSeparator}{Environment.GetEnvironmentVariable("PATH")}");

var builder = DistributedApplication.CreateBuilder(args);

// ── PostgreSQL 18 ──────────────────────────────────────────────────────────────
var postgres = builder.AddPostgres("postgres")
    .WithImage("postgres", "18")
    .WithDataVolume("crm-postgres-data")
    .WithPgAdmin();                         // pgAdmin UI at auto-assigned port

// Database name "DefaultConnection" → env var ConnectionStrings__DefaultConnection
var crmDb = postgres.AddDatabase("DefaultConnection", "crm");

// ── Valkey 9 ───────────────────────────────────────────────────────────────────
var valkey = builder.AddValkey("valkey")
    .WithDataVolume("crm-valkey-data");

// ── Keycloak 26 (container resource) ──────────────────────────────────────────
var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak", "26.0")
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http")
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    .WithEnvironment("KC_DB", "dev-mem")
    .WithArgs("start-dev", "--import-realm")
    .WithBindMount("../../infra/keycloak", "/opt/keycloak/data/import", isReadOnly: true)
    .WithHttpHealthCheck(endpointName: "http", path: "/realms/crm/.well-known/openid-configuration");

// ── OTEL Collector ─────────────────────────────────────────────────────────────
var otelCollector = builder.AddContainer("otel-collector",
        "otel/opentelemetry-collector-contrib", "0.148.0")
    .WithHttpEndpoint(port: 4317, targetPort: 4317, name: "otlp-grpc")
    .WithHttpEndpoint(port: 4318, targetPort: 4318, name: "otlp-http")
    .WithArgs("--config=/etc/otel/collector-config.yaml")
    .WithBindMount("../../infra/otel/collector-config.yaml",
        "/etc/otel/collector-config.yaml", isReadOnly: true);

// ── Backend (.NET 10 / HotChocolate) ──────────────────────────────────────────
var keycloakHttp = keycloak.GetEndpoint("http");
var otelHttp     = otelCollector.GetEndpoint("otlp-http");

// Run EF migrations before the API starts (MigrateAsync is blocked in NativeAOT)
var migrator = builder.AddProject<Projects.CRM_Migrator>("db-migrator")
    .WithReference(crmDb)
    .WaitFor(crmDb);

var backend = builder.AddProject<Projects.CRM_Api>("crm-backend")
    .WithReference(crmDb)           // ConnectionStrings__DefaultConnection
    .WithReference(valkey)           // ConnectionStrings__valkey
    .WithEnvironment("Keycloak__BaseUrl",    keycloakHttp)
    .WithEnvironment("Keycloak__Authority",
        ReferenceExpression.Create($"{keycloakHttp}/realms/crm"))
    .WithEnvironment("Keycloak__Audience",     "crm-backend")
    .WithEnvironment("Keycloak__ClientId",     "crm-backend")
    .WithEnvironment("Keycloak__ClientSecret", "crm-backend-secret")
    .WithEnvironment("Keycloak__Realm",        "crm")
    .WithEnvironment("Otel__ServiceName",      "crm-backend")
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT",
        ReferenceExpression.Create($"http://{otelHttp.Property(EndpointProperty.Host)}:{otelHttp.Property(EndpointProperty.Port)}"))
    .WaitForCompletion(migrator)
    .WaitFor(keycloak)
    .WaitFor(valkey);

// ── Frontend (Next.js 16) ──────────────────────────────────────────────────────
var backendHttp = backend.GetEndpoint("http");

builder.AddJavaScriptApp("crm-frontend", "../../frontend", "dev")
    .WithHttpEndpoint(port: 3000, env: "PORT")
    .WithEnvironment("GRAPHQL_API_URL",
        ReferenceExpression.Create($"{backendHttp}/graphql"))
    .WithEnvironment("NEXT_PUBLIC_GRAPHQL_URL",
        ReferenceExpression.Create($"{backendHttp}/graphql"))
    .WithEnvironment("NEXT_PUBLIC_KEYCLOAK_URL",    keycloakHttp)
    .WithEnvironment("NEXT_PUBLIC_KEYCLOAK_REALM",      "crm")
    .WithEnvironment("NEXT_PUBLIC_KEYCLOAK_CLIENT_ID",  "crm-frontend")
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT",
        ReferenceExpression.Create($"http://{otelHttp.Property(EndpointProperty.Host)}:{otelHttp.Property(EndpointProperty.Port)}"))
    .WithEnvironment("OTEL_SERVICE_NAME", "crm-frontend")
    .WaitFor(backend)
    .WaitFor(keycloak);

// ── Kubernetes publish target ──────────────────────────────────────────────────
builder.AddKubernetesEnvironment("k8s");

builder.Build().Run();

// ── Node.js discovery (fnm / nvm fallback) ────────────────────────────────────
// Returns the directory containing the node executable, or null if already on PATH.
static string? FindNodeBinDir()
{
    if (IsCommandAvailable("node")) return null;

    // fnm: resolve aliases/default symlink — same idea as NVM_SYMLINK, no subprocess needed
    // FNM_DIR default: %APPDATA%\fnm (Windows) or ~/.local/share/fnm (Unix)
    var fnmDir = Environment.GetEnvironmentVariable("FNM_DIR")
              ?? (OperatingSystem.IsWindows()
                  ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "fnm")
                  : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "fnm"));
    var fnmAlias = Path.Combine(fnmDir, "aliases", "default");
    if (Directory.Exists(fnmAlias))
    {
        // Symlink/junction points to the version folder, e.g. .../node-versions/v24.14.0
        var resolved = new DirectoryInfo(fnmAlias)
            .ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? fnmAlias;
        // node.exe lives in installation/ (Windows) or installation/bin/ (Unix)
        var installation = Path.Combine(resolved, "installation");
        var found = new[] { installation, Path.Combine(installation, "bin"), resolved }
            .FirstOrDefault(HasNodeExecutable);
        if (found is not null) return found;
    }

    // fnm fallback: spawn subprocess (fnm must be in PATH)
    var fromFnm = CaptureCommand("fnm", "exec", "--", "node", "-e", "process.execPath");
    if (fromFnm is not null)
        return Path.GetDirectoryName(fromFnm.Trim());

    // nvm-windows: NVM_SYMLINK points to the active version folder
    var nvmSymlink = Environment.GetEnvironmentVariable("NVM_SYMLINK");
    if (!string.IsNullOrEmpty(nvmSymlink) && HasNodeExecutable(nvmSymlink))
        return nvmSymlink;

    // nvm Unix: NVM_DIR/alias/default → resolve version → .../bin
    var nvmDir = Environment.GetEnvironmentVariable("NVM_DIR")
              ?? Path.Combine(
                     Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                     ".nvm");
    var aliasFile = Path.Combine(nvmDir, "alias", "default");
    if (File.Exists(aliasFile))
    {
        var version = File.ReadAllText(aliasFile).Trim();
        var bin = Path.Combine(nvmDir, "versions", "node", version, "bin");
        if (HasNodeExecutable(bin)) return bin;
    }

    return null;
}

static bool IsCommandAvailable(string command)
{
    try
    {
        using var p = Process.Start(new ProcessStartInfo(command, "--version")
        {
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
        });
        return p?.WaitForExit(3000) == true && p.ExitCode == 0;
    }
    catch { return false; }
}

static string? CaptureCommand(string fileName, params string[] arguments)
{
    try
    {
        var psi = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
        };
        foreach (var arg in arguments) psi.ArgumentList.Add(arg);
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit(5000);
        return p.ExitCode == 0 ? output : null;
    }
    catch { return null; }
}

static bool HasNodeExecutable(string dir) =>
    File.Exists(Path.Combine(dir, "node")) ||
    File.Exists(Path.Combine(dir, "node.exe"));
