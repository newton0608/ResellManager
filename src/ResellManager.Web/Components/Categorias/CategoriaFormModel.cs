using System.ComponentModel.DataAnnotations;
using ResellManager.Application.DTOs;

namespace ResellManager.Web.Components.Categorias;

public sealed class CategoriaFormModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    public string Nombre { get; set; } = string.Empty;

    public ResellManager.Domain.Enums.TipoProductoCategoria TipoProducto {get;set;}
    public string? Observaciones { get; set; }
    public int? CategoriaPadreId { get; set; }

    public CategoriaInput ToInput() => new(Nombre, Observaciones, CategoriaPadreId) {TipoProducto=TipoProducto};

    public static CategoriaFormModel FromDto(CategoriaDto categoria) =>
        new()
        {
            Nombre = categoria.Nombre,TipoProducto=categoria.TipoProducto,
            Observaciones = categoria.Observaciones,
            CategoriaPadreId = categoria.CategoriaPadreId,
        };
}
