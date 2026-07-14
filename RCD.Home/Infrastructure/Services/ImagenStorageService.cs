using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using RCD.Home.Application.Interfaces;

namespace RCD.Home.Infrastructure.Services
{
    public class ImagenStorageService : IImagenStorageService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Whitelist de extensiones permitidas y su "firma" real de archivo (magic numbers)
        private static readonly Dictionary<string, List<byte[]>> FirmasPermitidas = new()
        {
            [".jpg"] = new() { new byte[] { 0xFF, 0xD8, 0xFF } },
            [".jpeg"] = new() { new byte[] { 0xFF, 0xD8, 0xFF } },
            [".png"] = new() { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } },
            [".webp"] = new() { new byte[] { 0x52, 0x49, 0x46, 0x46 } } // "RIFF", WEBP va después
        };

        private const long TamanoMaximoBytes = 5 * 1024 * 1024; // 5 MB
        private readonly string _rutaBase;
        private readonly string _urlBase;

        public ImagenStorageService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _rutaBase = configuration["Home:Imagenes:RutaFisica"]
                ?? @"C:\AppData\LandingImages\Ofertas";

            _urlBase = configuration["Home:Imagenes:UrlPublica"]
                ?? "/media/ofertas";

            _httpContextAccessor = httpContextAccessor;

            if (!Directory.Exists(_rutaBase))
                Directory.CreateDirectory(_rutaBase);
        }

        public async Task<string> GuardarAsync(IFormFile archivo)
        {
            if (archivo is null || archivo.Length == 0)
                throw new ArgumentException("Archivo vacío o inválido.");

            if (archivo.Length > TamanoMaximoBytes)
                throw new ArgumentException("El archivo excede el tamaño máximo permitido (5 MB).");

            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();

            if (!FirmasPermitidas.ContainsKey(extension))
                throw new ArgumentException("Tipo de archivo no permitido. Solo JPG, PNG o WEBP.");

            // Validar la firma real del archivo, no solo la extensión
            await ValidarFirmaRealAsync(archivo, extension);

            // Nombre 100% generado por el servidor, nunca por el cliente
            var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(_rutaBase, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.CreateNew))
            {
                await archivo.CopyToAsync(stream);
            }

            return nombreArchivo;
        }

        public Task EliminarAsync(string? nombreArchivo)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivo))
                return Task.CompletedTask;

            var nombreSeguro = Path.GetFileName(nombreArchivo);
            var rutaCompleta = Path.Combine(_rutaBase, nombreSeguro);

            var rutaBaseCompleta = Path.GetFullPath(_rutaBase);
            var rutaFinalCompleta = Path.GetFullPath(rutaCompleta);

            if (!rutaFinalCompleta.StartsWith(rutaBaseCompleta, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Ruta de archivo inválida.");

            if (File.Exists(rutaFinalCompleta))
                File.Delete(rutaFinalCompleta);

            return Task.CompletedTask;
        }

        public string ObtenerUrlPublica(string nombreArchivo)
        {
            var request = _httpContextAccessor.HttpContext?.Request;
            var origen = request is not null
                ? $"{request.Scheme}://{request.Host}"
                : ""; // fallback si no hay contexto HTTP

            return $"{origen}{_urlBase}/{Path.GetFileName(nombreArchivo)}";
        }

        private static async Task ValidarFirmaRealAsync(IFormFile archivo, string extension)
        {
            var firmas = FirmasPermitidas[extension];
            var maxLen = firmas.Max(f => f.Length);
            var buffer = new byte[maxLen];

            using (var stream = archivo.OpenReadStream())
            {
                var totalLeido = 0;

                // Se lee en bucle hasta llenar el buffer o llegar al final del archivo.
                while (totalLeido < maxLen)
                {
                    var leido = await stream.ReadAsync(buffer.AsMemory(totalLeido, maxLen - totalLeido));

                    if (leido == 0)
                        break; // fin del archivo antes de completar el buffer

                    totalLeido += leido;
                }

                if (totalLeido < maxLen)
                    throw new ArgumentException("El archivo es demasiado pequeño para ser una imagen válida.");
            }

            var coincide = firmas.Any(firma =>
                buffer.Take(firma.Length).SequenceEqual(firma));

            if (!coincide)
                throw new ArgumentException("El contenido del archivo no coincide con su extensión.");
        }
    }
}