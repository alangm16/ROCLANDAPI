using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RCD.Home.Application.DTOs;

public class OfertaImagenUploadDto
{
    [Required]
    public IFormFile Archivo { get; set; } = default!;

    [MaxLength(150)]
    public string? Titulo { get; set; }

    [MaxLength(500)]
    public string? EnlaceDestino { get; set; }

    public bool MostrarEnCarrusel { get; set; } = true;

    public bool MostrarEnSeccion { get; set; } = true;
}

public class OfertaImagenDto
{
    public int Id { get; set; }

    public string UrlImagen { get; set; } = string.Empty; // ruta pública servida, no la física en disco

    public string? Titulo { get; set; }

    public string? EnlaceDestino { get; set; }

    public int Orden { get; set; }

    public bool MostrarEnCarrusel { get; set; }

    public bool MostrarEnSeccion { get; set; }

    public bool Activo { get; set; }

    public DateTime FechaCreacion { get; set; }
}

public class OfertaImagenUpdateDto
{
    [Required]
    public int Id { get; set; }

    [MaxLength(150)]
    public string? Titulo { get; set; }

    [MaxLength(500)]
    public string? EnlaceDestino { get; set; }
}

public class OfertaImagenReordenDto
{
    [Required]
    public List<OfertaImagenOrdenItem> Items { get; set; } = new();
}

public class OfertaImagenOrdenItem
{
    [Required]
    public int Id { get; set; }

    [Required]
    public int Orden { get; set; }
}

public class OfertaImagenVisibilidadDto
{
    [Required]
    public int Id { get; set; }

    public bool MostrarEnCarrusel { get; set; }

    public bool MostrarEnSeccion { get; set; }
}