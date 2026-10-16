using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Velyra.Application.DTOs;
using Velyra.Application.Services;

namespace Velyra.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PlanosController : ControllerBase
{
    private readonly IPlanoService _planoService;

    public PlanosController(IPlanoService planoService)
    {
        _planoService = planoService
            ?? throw new ArgumentNullException(nameof(planoService));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PlanoDto>>> GetAll()
    {
        var planos = await _planoService.GetAllAsync();
        return Ok(planos);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlanoDto>> GetById(Guid id)
    {
        var plano = await _planoService.GetByIdAsync(id);
        return Ok(plano);
    }

    [HttpPost]
    public async Task<ActionResult<PlanoDto>> Create(CreatePlanoDto dto)
    {
        var plano = await _planoService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = plano.Id },
            plano);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdatePlanoDto dto)
    {
        await _planoService.UpdateAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _planoService.DeleteAsync(id);
        return NoContent();
    }
}
