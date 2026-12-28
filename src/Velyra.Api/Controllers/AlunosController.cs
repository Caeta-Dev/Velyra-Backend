using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Threading.Tasks;
using Velyra.Application.DTOs;
using Velyra.Application.Services;

namespace Velyra.Api.Controllers;

[ApiController]
[Authorize]
[Route("[controller]")]
public class AlunosController : ControllerBase
{
    private readonly IAlunoService _alunoService;

    public AlunosController(IAlunoService alunoService)
    {
        _alunoService = alunoService ?? throw new ArgumentNullException(nameof(alunoService));
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AlunoDto>>> GetAlunos(
        [FromQuery] AlunoFilterDto filter,
        [FromQuery] PageParamsDto pageParams)
    {
        var result = await _alunoService.GetAlunosAsync(filter, pageParams);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AlunoDto>> GetAlunoById(Guid id) =>
        Ok(await _alunoService.GetAlunoByIdAsync(id));

    [HttpPost]
    public async Task<ActionResult<AlunoDto>> CreateAluno([FromBody] CreateAlunoDto dto)
    {
        var result = await _alunoService.CreateAlunoAsync(dto);
        return CreatedAtAction(nameof(GetAlunos), new { id = result.Id }, result);
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateAlunoStatusDto dto)
    {
        await _alunoService.UpdateStatusAsync(id, dto.Status);
        return NoContent();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAluno(Guid id, [FromBody] UpdateAlunoDto dto)
    {
        await _alunoService.UpdateAlunoAsync(id, dto);
        return NoContent();
    }
}

public class UpdateAlunoStatusDto
{
    public string Status { get; set; } = string.Empty;
}
