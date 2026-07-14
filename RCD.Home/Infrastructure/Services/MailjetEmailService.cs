using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RCD.Home.Application.DTOs;
using RCD.Home.Application.Interfaces;
using RCD.Home.Infrastructure.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace RCD.Home.Infrastructure.Services
{
    public class MailjetEmailService : IMailjetEmailService
    {
        private readonly HttpClient _httpClient;
        private readonly MailjetOptions _options;
        private readonly ILogger<MailjetEmailService> _logger;

        public MailjetEmailService(
            HttpClient httpClient,
            IOptions<MailjetOptions> options,
            ILogger<MailjetEmailService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;

            _httpClient.BaseAddress = new Uri("https://api.mailjet.com/");

            var credentials = Convert.ToBase64String(
                Encoding.ASCII.GetBytes($"{_options.ApiKey}:{_options.ApiSecret}")
            );

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);

            _httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json")
            );

            _logger.LogInformation(
                "MailjetEmailService inicializado. FromEmail={FromEmail} TemplateId={TemplateId} Recipients={Recipients}",
                _options.FromEmail,
                _options.ContactoTemplateId,
                _options.Recipients.Count
            );
        }

        public async Task SendContactoEmailAsync(ContactoDto contacto)
        {
            var requestId = Guid.NewGuid().ToString("N");

            _logger.LogInformation("[{RequestId}] INICIO envío Mailjet contacto", requestId);

            try
            {
                var variables = new
                {
                    nombre = contacto.Nombre,
                    telefono = contacto.Telefono,
                    correo = contacto.Correo,
                    empresa = contacto.Empresa,
                    mensaje = contacto.Mensaje,
                    fecha = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    anio = DateTime.UtcNow.Year.ToString()
                };

                var toRecipients = _options.Recipients.Select(r => new
                {
                    Email = r.Email,
                    Name = r.Name
                }).ToArray();

                var payload = new
                {
                    SandboxMode = false,
                    Messages = new[]
                    {
                new
                {
                    From = new
                    {
                        Email = _options.FromEmail,
                        Name = _options.FromName
                    },
                    To = toRecipients,
                    Subject = $"Contacto: {contacto.Nombre}",
                    TemplateID = _options.ContactoTemplateId,
                    TemplateLanguage = true,
                    Variables = variables,
                    CustomID = $"contacto-{requestId}"
                }
            }
                };

                var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                _logger.LogInformation("[{RequestId}] Payload Mailjet:\n{Payload}", requestId, json);

                var response = await _httpClient.PostAsJsonAsync("v3.1/send", payload);
                var responseBody = await response.Content.ReadAsStringAsync();

                _logger.LogInformation("[{RequestId}] HTTP StatusCode: {StatusCode}",
                    requestId, response.StatusCode);

                _logger.LogInformation("[{RequestId}] Raw Mailjet Response Body:\n{Body}",
                    requestId, responseBody);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("[{RequestId}] ERROR Mailjet HTTP no exitoso. Status={StatusCode} Body={Body}",
                        requestId, response.StatusCode, responseBody);

                    throw new InvalidOperationException("Mailjet rechazó la solicitud.");
                }

                using var doc = JsonDocument.Parse(responseBody);

                var status = doc.RootElement
                    .GetProperty("Messages")[0]
                    .GetProperty("Status")
                    .GetString();

                _logger.LogInformation("[{RequestId}] Mailjet Message Status: {Status}",
                    requestId, status);

                _logger.LogInformation("[{RequestId}] FIN envío Mailjet OK", requestId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{RequestId}] EXCEPCIÓN enviando Mailjet", requestId);
                throw;
            }
        }
    }
}