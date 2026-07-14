using RCD.Home.Application.DTOs;

namespace RCD.Home.Application.Interfaces
{
    public interface IOfertaImagenService
    {
        Task<List<OfertaImagenDto>> GetAllAsync();
        Task<OfertaImagenDto> GetByIdAsync(int id);
        Task<List<OfertaImagenDto>> GetActivasAsync();
        Task<OfertaImagenDto> UploadAsync(OfertaImagenUploadDto dto);
        Task DeleteAsync(int id);
        Task ReordenarAsync(OfertaImagenReordenDto dto);
        Task<OfertaImagenDto> ActualizarVisibilidadAsync(OfertaImagenVisibilidadDto dto);
        Task<OfertaImagenDto> UpdateDatosAsync(OfertaImagenUpdateDto dto);
    }
}