using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuestPDF.Infrastructure;
using RCD.Shared.Kernel.Modularity;
using RCD.Shared.Kernel.Settings;
using Rocland.Api.Middleware;
using Serilog;
using Serilog.Events;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;

// ─────────────────────────────────────────────────────────────────────────────
// LOGGING TEMPRANO
// Se configura antes del builder para capturar errores de arranque.
// ─────────────────────────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override("RCD", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/rocland-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// ─────────────────────────────────────────────────────────────────────────────
// CARGA DE CONFIGURACIÓN DE MÓDULOS
// Cada módulo puede tener su propio appsettings.json dentro de /Modules.
// ─────────────────────────────────────────────────────────────────────────────
var modulesPath = Path.Combine(AppContext.BaseDirectory, "Modules");
var environmentName = builder.Environment.EnvironmentName;
Directory.CreateDirectory(modulesPath);

foreach (var moduleDir in Directory.GetDirectories(modulesPath))
{
    var moduleName = Path.GetFileName(moduleDir);

    var baseConfig = Path.Combine(moduleDir, "appsettings.json");
    if (File.Exists(baseConfig))
    {
        builder.Configuration.AddJsonFile(baseConfig, optional: true, reloadOnChange: true);
        Log.Information("[Host] ⚙️  Config base cargada: {Module}", moduleName);
    }

    var envConfig = Path.Combine(moduleDir, $"appsettings.{environmentName}.json");
    if (File.Exists(envConfig))
    {
        builder.Configuration.AddJsonFile(envConfig, optional: true, reloadOnChange: true);
        Log.Information("[Host] 🔒 Config de entorno cargada: {Module} ({Env})", moduleName, environmentName);
    }

    var secretsConfig = Path.Combine(moduleDir, "appsettings.Secrets.json");
    if (File.Exists(secretsConfig))
    {
        builder.Configuration.AddJsonFile(secretsConfig, optional: true, reloadOnChange: true);
        Log.Information("[Host] 🔑 Secretos cargados para el módulo: {Module}", moduleName);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// DESCUBRIMIENTO DINÁMICO DE MÓDULOS (DLLs)
// ─────────────────────────────────────────────────────────────────────────────
var moduleAssemblies = Directory
    .GetFiles(modulesPath, "RCD.*.dll", SearchOption.AllDirectories)
    .Select(Assembly.LoadFrom)
    .ToList();

var modules = new List<IRoclandModule>();
var loadedModuleNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

foreach (var assembly in moduleAssemblies)
{
    var moduleTypes = assembly.GetTypes()
        .Where(t => typeof(IRoclandModule).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

    foreach (var type in moduleTypes)
    {
        if (Activator.CreateInstance(type) is IRoclandModule instance)
        {
            if (!loadedModuleNames.Add(instance.Name))
            {
                //Log.Warning("[Host] ⚠️  Módulo duplicado ignorado: {Name} (ya cargado)", instance.Name);
                continue;
            }

            modules.Add(instance);
            Log.Information("[Host] 📦 Módulo cargado: {Name} v{Version}", instance.Name, instance.Version);
        }
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// INFRAESTRUCTURA COMPARTIDA DEL HOST
// ─────────────────────────────────────────────────────────────────────────────

builder.Services.AddSignalR();

// ── JWT ───────────────────────────────────────────────────────────────────────
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
          ?? throw new InvalidOperationException("Jwt config missing");

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = "nombreRol"
        };

        options.Events = new JwtBearerEvents
        {
            // Cada módulo puede engancharse aquí (p. ej. AccesoControl para SignalR)
            OnMessageReceived = async context =>
            {
                foreach (var module in modules)
                    await module.OnJwtMessageReceived(context);
            }
        };
    });

builder.Services.AddHttpContextAccessor();

// ── Autorización — cada módulo registra sus propias políticas ─────────────────
builder.Services.AddAuthorization(options =>
{
    foreach (var module in modules)
        module.ConfigureAuthorization(options);
});

// ── Swagger ───────────────────────────────────────────────────────────────────
// Cada módulo declara sus SwaggerDocs; el host solo orquesta el registro.
// Para añadir un módulo: implementa IRoclandModule.SwaggerDocs en su Module.cs.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    var registeredDocs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    foreach (var module in modules)
    {
        foreach (var doc in module.SwaggerDocs)
        {
            if (!registeredDocs.Add(doc.GroupName))
            {
                //Log.Warning("[Host] ⚠️  SwaggerDoc duplicado ignorado: {GroupName} (módulo: {Module})",
                //    doc.GroupName, module.Name);
                continue;
            }

            c.SwaggerDoc(doc.GroupName, new OpenApiInfo
            {
                Title = doc.Title,
                Version = doc.Version,
                Description = doc.Description
            });
        }
    }

    c.ResolveConflictingActions(descriptions => descriptions.First());

    c.DocInclusionPredicate((docName, apiDesc) =>
    {
        if (!apiDesc.TryGetMethodInfo(out _)) return false;
        return apiDesc.GroupName == docName;
    });

    // Soporte de token JWT en la UI de Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Ingresa: Bearer {tu_token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ── Proxy inverso (Caddy / Nginx) ─────────────────────────────────────────────
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// ── HSTS ─────────────────────────────────────────────────────────────────────
builder.Services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(365);
});

// ── CORS ──────────────────────────────────────────────────────────────────────
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularPanelPolicy", policy =>
    {
        if (allowedOrigins.Length > 0)
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
    });

    options.AddPolicy("MobilePolicy", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// ── Rate Limiting ─────────────────────────────────────────────────────────────
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddFixedWindowLimiter("FormSubmissionLimit", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(3);
        opt.PermitLimit = 10;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
});

// ── QuestPDF ──────────────────────────────────────────────────────────────────
QuestPDF.Settings.License = LicenseType.Community;

// ─────────────────────────────────────────────────────────────────────────────
// INYECCIÓN DE DEPENDENCIAS DE MÓDULOS
// ─────────────────────────────────────────────────────────────────────────────
foreach (var module in modules)
    module.ConfigureServices(builder.Services, builder.Configuration);

// ─────────────────────────────────────────────────────────────────────────────
// MEDIATR — BUS DE EVENTOS
// ─────────────────────────────────────────────────────────────────────────────
var allAssemblies = new List<Assembly> { typeof(Program).Assembly };
allAssemblies.AddRange(moduleAssemblies);

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblies(allAssemblies.ToArray()));

// ─────────────────────────────────────────────────────────────────────────────
// MANEJO GLOBAL DE EXCEPCIONES
// ─────────────────────────────────────────────────────────────────────────────
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase; // ← agregar esto
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
    });

// ─────────────────────────────────────────────────────────────────────────────
// PIPELINE DE MIDDLEWARE
// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        // Cada módulo declara sus endpoints; el host los itera.
        foreach (var module in modules)
            foreach (var doc in module.SwaggerDocs)
                c.SwaggerEndpoint($"/swagger/{doc.GroupName}/swagger.json", doc.Title);
    });
}

app.UseRateLimiter();
app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.UseRouting();
app.UseCors("AngularPanelPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.UseSerilogRequestLogging(options =>
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} → {StatusCode} en {Elapsed:0}ms");

// Cada módulo registra sus propios endpoints, hubs SignalR, etc.
foreach (var module in modules)
    module.ConfigureApplication(app);

app.MapControllers();

// ─────────────────────────────────────────────────────────────────────────────
// MIGRACIONES AUTOMÁTICAS
// ─────────────────────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var dbContextTypes = moduleAssemblies
        .SelectMany(a => a.GetTypes())
        .Where(t => typeof(DbContext).IsAssignableFrom(t) && !t.IsAbstract);

    foreach (var dbContextType in dbContextTypes)
    {
        try
        {
            if (scope.ServiceProvider.GetRequiredService(dbContextType) is DbContext dbContext)
            {
                Log.Information("[Host] Migrando: {DbContext}", dbContextType.Name);
                dbContext.Database.Migrate();
                Log.Information("[Host] Migración completada: {DbContext}", dbContextType.Name);
            }
        }
        catch (Exception ex)
        {
            Log.Error("[Host] Error migrando {DbContext}: {Message}", dbContextType.Name, ex.Message);
        }
    }
}

app.Run();