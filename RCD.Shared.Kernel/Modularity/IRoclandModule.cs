using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using JwtMessageReceivedContext = Microsoft.AspNetCore.Authentication.JwtBearer.MessageReceivedContext;

namespace RCD.Shared.Kernel.Modularity
{
    public interface IRoclandModule
    {
        // ── Identificación ────────────────────────────────────────────────────
        string Name { get; }
        string Version { get; }

        /// <summary>
        /// Documentos Swagger que este módulo expone (GroupName, Title, Description).
        /// El host los registra automáticamente en SwaggerGen y en la UI.
        /// </summary>
        IEnumerable<ModuleSwaggerDoc> SwaggerDocs => Enumerable.Empty<ModuleSwaggerDoc>();

        // ── Fase de IoC ───────────────────────────────────────────────────────
        void ConfigureServices(IServiceCollection services, IConfiguration configuration);

        /// <summary>
        /// Políticas de autorización propias del módulo.
        /// El host invoca este método al registrar AddAuthorization.
        /// </summary>
        void ConfigureAuthorization(AuthorizationOptions options) { }

        /// <summary>
        /// Hook para extraer el token JWT en protocolos alternativos (SignalR/SSE).
        /// Por defecto no hace nada; módulos con hubs sobreescriben este método.
        /// </summary>
        Task OnJwtMessageReceived(JwtMessageReceivedContext context) => Task.CompletedTask;

        // ── Fase de Pipeline HTTP ─────────────────────────────────────────────
        void ConfigureApplication(IApplicationBuilder app);
    }

    /// <summary>Describe un documento Swagger que un módulo registra en el host.</summary>
    public sealed record ModuleSwaggerDoc(
        string GroupName,
        string Title,
        string Description,
        string Version = "v1");
}