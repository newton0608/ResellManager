using ResellManager.Application.Common;
using ResellManager.Application.DTOs;

namespace ResellManager.Application.Interfaces;

public enum AccionProducto { Precio, ImagenPrincipal, Archivar, Eliminar, Restaurar }
public sealed record ProductoSeleccion(int Id, long Version);
public sealed record ProductoElegibilidad(ProductoDto Producto, bool Elegible, string Motivo);
public sealed record ProductoGestionResultado(IReadOnlyList<int> Productos, AccionProducto Accion);

/// <summary>Alcance explícito, puntual y atómico; nunca expande una selección por su grupo.</summary>
public interface IProductoGestionService
{
    Task<ServiceResult<IReadOnlyList<ProductoDto>>> AlcanceAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<ProductoElegibilidad>>> RevisarAsync(IReadOnlyList<int> ids,
        AccionProducto accion, CancellationToken ct = default);
    Task<ServiceResult<ProductoGestionResultado>> AplicarAsync(IReadOnlyList<ProductoSeleccion> seleccion,
        AccionProducto accion, decimal? precio, Stream? imagen, string clave, CancellationToken ct = default);
}
