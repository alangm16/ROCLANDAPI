using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.Home.Application.DTOs;
using RCD.Home.Application.Interfaces;


namespace RCD.Home.Web.Controllers.Web
{
    [ApiController]
    [Route("api/web/home/[controller]")]
    [ApiExplorerSettings(GroupName = "web-home")]
    public class ContactoController : ControllerBase
    {
        private readonly IContactoService _contactoService;

        public ContactoController (IContactoService contactoService)
        {
            _contactoService = contactoService;
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] ContactoDto contacto)
        {
            await _contactoService.HandleAsync(contacto);
            return Ok(new { success = true });
        }
    }
}
