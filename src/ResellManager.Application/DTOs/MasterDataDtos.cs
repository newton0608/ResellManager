namespace ResellManager.Application.DTOs;

public sealed record ClienteInput(string Nombres, string? Apellidos, string Telefono, string? Direccion, string? Observaciones);
public sealed record ClienteDto(int Id, string Nombres, string? Apellidos, string Telefono, string? Direccion, string? Observaciones, decimal Saldo);

public sealed record CategoriaInput(string Nombre, string? Observaciones, int? CategoriaPadreId = null)
{ public ResellManager.Domain.Enums.TipoProductoCategoria? TipoProducto { get; init; } }
public sealed record CategoriaDto(int Id, string Nombre, string? Observaciones,
    int? CategoriaPadreId = null, string? CategoriaPadre = null, bool TieneSubcategorias = false)
{ public ResellManager.Domain.Enums.TipoProductoCategoria TipoProducto { get; init; } }

public sealed record ProductoInput(string? CodigoBarras, string Nombre, string? Descripcion, string? Marca, string? Modelo, string? Color, string? Talla, decimal PrecioSugerido, int CategoriaId, decimal? ContenidoMl = null, decimal? PesoGramos = null, string? Presentacion = null, int? CategoriaPrincipalId = null)
{
    public long? VersionEsperada { get; init; }
    public bool ConfirmarCambioTalla { get; init; }
    public bool EsCalzado { get; init; }
    public ResellManager.Domain.Enums.TipoTallaCalzado TipoTalla { get; init; }
    // Entrada textual estricta: evita aceptar exponentes o signos tras perder su representación JSON.
    public string? TallaHombre { get; init; }
    public string? TallaMujer { get; init; }
}
public sealed record ProductoDto(int Id, string CodigoInterno, string? CodigoBarras, string Nombre, string? Descripcion, string? Marca, string? Modelo, string? Color, string? Talla, decimal PrecioSugerido, int CategoriaId, string Categoria, decimal? ContenidoMl = null, decimal? PesoGramos = null, string? Presentacion = null, string? ImagenPrincipalRuta = null)
{
    public bool EsCalzado { get; init; }
    public ResellManager.Domain.Enums.TipoTallaCalzado TipoTalla { get; init; }
    public decimal? TallaHombre { get; init; }
    public decimal? TallaMujer { get; init; }
    public string? TallaVisible => ResellManager.Application.Common.TallasCalzado.Mostrar(Talla, TipoTalla, TallaHombre, TallaMujer);
    public Guid? GrupoId { get; init; }
    public bool Archivado { get; init; }
    public long Version { get; init; }
}

public sealed record ProveedorInput(string Nombre, string? Telefono, string? CodigoPais, string? Descripcion);
public sealed record ProveedorDto(int Id, string Nombre, string? Telefono, string? CodigoPais, string? Descripcion);
