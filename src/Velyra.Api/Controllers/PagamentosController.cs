using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Velyra.Application.DTOs;
using Velyra.Application.Services;

namespace Velyra.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PagamentosController : ControllerBase
{
    private readonly IPagamentoService _pagamentoService;

    public PagamentosController(IPagamentoService pagamentoService)
    {
        _pagamentoService = pagamentoService
            ?? throw new ArgumentNullException(nameof(pagamentoService));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PagamentoDto>>> GetAll()
    {
        var pagamentos = await _pagamentoService.GetAllAsync();
        return Ok(pagamentos);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PagamentoDto>> GetById(Guid id)
    {
        var pagamento = await _pagamentoService.GetByIdAsync(id);
        return Ok(pagamento);
    }

    [HttpGet("inadimplentes")]
    public async Task<ActionResult<IEnumerable<PagamentoDto>>> GetInadimplentes()
    {
        var pagamentos = await _pagamentoService.GetInadimplentesAsync();
        return Ok(pagamentos);
    }

    [HttpPost]
    public async Task<ActionResult<PagamentoDto>> Create(CreatePagamentoDto dto)
    {
        var pagamento = await _pagamentoService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = pagamento.Id },
            pagamento);
    }

    [HttpPut("{id:guid}/baixa")]
    public async Task<ActionResult<PagamentoDto>> Baixar(
        Guid id,
        BaixaPagamentoDto dto)
    {
        var pagamento = await _pagamentoService.BaixarAsync(id, dto);
        return Ok(pagamento);
    }
}
