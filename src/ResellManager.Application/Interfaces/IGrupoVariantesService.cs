using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
namespace ResellManager.Application.Interfaces;

public sealed record GrupoResumenDto(Guid Id, string Nombre, int Miembros);
public sealed record GruposPaginaDto(IReadOnlyList<GrupoResumenDto> Grupos, bool HayMas);
public sealed record MiembroVarianteDto(ProductoDto Producto, int Existencias, string Atributos, Guid? GrupoId) {public string? NombreGrupo {get;init;} }
public sealed record GrupoEdicionDto(Guid Id, string Nombre, string Revision, IReadOnlyList<MiembroVarianteDto> Miembros);
public sealed record SeleccionVariantesEtiquetas(Guid GrupoId, string Revision, IReadOnlyList<CopiasEtiquetaInput> Variantes);
public sealed record VarianteNuevaInput(string? Talla, string? TallaHombre = null, string? TallaMujer = null, string? CodigoBarras = null);
public sealed record CrearVariantesInput(int OrigenId, long VersionOrigen, ProductoInput Datos, IReadOnlyList<VarianteNuevaInput> Tallas,
    Guid? GrupoId, string? RevisionGrupo, string NombreGrupo, bool CopiarImagenes, string Clave);
public sealed record ContadoresGruposDto(int ProductosActivos,int ConGrupo,int SinGrupo,int Grupos);
public sealed record ExploracionProductosDto(IReadOnlyList<MiembroVarianteDto> Productos,bool HayMas,ProductoCursorDto? SiguienteCursor);
public sealed record VistaAgrupadaCursor(int Orden,string Contexto);
public sealed record MaestroVisualDto(string Clave,Guid? GrupoId,string Nombre,string? Marca,string? Categoria,int Coincidencias,int Variantes,decimal PrecioMinimo,decimal PrecioMaximo,int Existencias,ProductoDto Portada);
public sealed record VistaAgrupadaDto(IReadOnlyList<MaestroVisualDto> Maestros,bool HayMas,VistaAgrupadaCursor? SiguienteCursor);
public interface IGrupoVariantesService
{
    Task<ServiceResult<ContadoresGruposDto>> ContadoresAsync(CancellationToken ct=default);
    Task<ServiceResult<ExploracionProductosDto>> ExplorarAsync(ProductoFiltros filtros,string? termino=null,int? categoriaId=null,ProductoCursorDto? cursor=null,CancellationToken ct=default);
    Task<ServiceResult<VistaAgrupadaDto>> VistaAgrupadaAsync(ProductoFiltros filtros,string? termino=null,int? categoriaId=null,VistaAgrupadaCursor? cursor=null,CancellationToken ct=default);
    Task<ServiceResult<GruposPaginaDto>> ListarAsync(string? termino = null, int pagina = 0, int? categoriaId=null, bool archivados=false, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<MiembroVarianteDto>>> SeleccionAsync(IReadOnlyList<int> ids, CancellationToken ct = default);
    Task<ServiceResult<GrupoEdicionDto>> ObtenerAsync(Guid id, CancellationToken ct = default);
    Task<ServiceResult<GrupoEdicionDto?>> PorProductoAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<GrupoEdicionDto>> GuardarAsync(Guid? id, string? revision, string nombre, IReadOnlyList<ProductoSeleccion> miembros, string? clave=null, CancellationToken ct = default);
    Task<ServiceResult> DisolverAsync(Guid id, string revision, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<MiembroVarianteDto>>> SugerirAsync(int productoId, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<MiembroVarianteDto>>> ValidarEtiquetasAsync(SeleccionVariantesEtiquetas seleccion, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<ProductoDto>>> CrearVariantesAsync(CrearVariantesInput input, CancellationToken ct = default);
}
