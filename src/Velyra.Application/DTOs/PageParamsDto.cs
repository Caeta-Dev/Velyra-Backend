using System.ComponentModel.DataAnnotations;

namespace Velyra.Application.DTOs;

public class PageParamsDto
{
    [Range(1, int.MaxValue, ErrorMessage = "A página deve ser maior ou igual a 1.")]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "O tamanho da página deve estar entre 1 e 100.")]
    public int PageSize { get; set; } = 10;
}
