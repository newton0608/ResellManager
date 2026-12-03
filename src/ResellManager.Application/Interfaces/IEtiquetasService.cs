using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
namespace ResellManager.Application.Interfaces;
public sealed record CopiasEtiquetaInput(int ProductoId,int Copias);
public sealed record PerfilEtiquetas(decimal AnchoMm=50,decimal AltoMm=30,decimal MargenMm=2,int Dpi=203);
public sealed record FilaEtiquetaDto(int ProductoId,string Nombre,string Codigo,decimal Precio,int Copias,string Atributos,string? ErrorDiseno=null);
public sealed record LoteEtiquetasDto(Guid Id,DateTime CreadoUtc,DateTime? ImpresoUtc,PerfilEtiquetas Perfil,IReadOnlyList<FilaEtiquetaDto> Filas,int Total,bool Desactualizado,int Version=1);
public interface IEtiquetasService
{
    Task<ServiceResult<LoteEtiquetasDto>> PrepararAsync(IReadOnlyList<CopiasEtiquetaInput> productos,PerfilEtiquetas perfil,string clave,CancellationToken ct=default);
    Task<ServiceResult<LoteEtiquetasDto>> ObtenerAsync(Guid id,CancellationToken ct=default);
    Task<ServiceResult<ArchivoInformeDto>> ExportarAsync(Guid id,string formato,CancellationToken ct=default);
    Task<ServiceResult<ArchivoInformeDto>> VistaPreviaAsync(Guid id,int productoId,CancellationToken ct=default);
    Task<ServiceResult> ConfirmarImpresionAsync(Guid id,CancellationToken ct=default);
    Task<ServiceResult<IReadOnlyList<CopiasEtiquetaInput>>> CopiasPorExistenciasAsync(IReadOnlyList<int> productos,CancellationToken ct=default);
    Task<ServiceResult<LoteB1Dto>> PrepararB1Async(Guid id,decimal x=0,decimal y=0,CancellationToken ct=default);
    Task<ServiceResult> ReclamarImpresionB1Async(Guid id,AjustesB1 ajustes,CancellationToken ct=default);
}

public sealed record AjustesB1(int Densidad=3,decimal X=0,decimal Y=0);
public sealed record ImagenB1Dto(int ProductoId,string Nombre,int Copias,string PngBase64);
public sealed record LoteB1Dto(Guid Id,int Total,int Ancho,int Alto,int Dpi,bool IntentoRegistrado,IReadOnlyList<ImagenB1Dto> Filas);
