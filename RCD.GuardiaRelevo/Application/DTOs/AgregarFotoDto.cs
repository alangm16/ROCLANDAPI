using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RCD.GuardiaRelevo.Application.DTOs
{
    public class AgregarFotoDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "IdChecklist debe ser mayor a 0.")]
        public int IdChecklist { get; set; }

        [Required]
        public byte[] Foto { get; set; } = [];

        [Required]
        [MaxLength(20)]
        public string MimeType { get; set; } = "image/jpeg";
    }
}
