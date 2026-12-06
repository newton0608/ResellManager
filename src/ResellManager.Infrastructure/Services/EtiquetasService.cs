using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Infrastructure.Persistence;
using SkiaSharp;

namespace ResellManager.Infrastructure.Services;

public sealed partial class EtiquetasService(ResellManagerDbContext db, ICuentaOperativa acceso, TimeProvider reloj) : IEtiquetasService
{
    private sealed record Datos(PerfilEtiquetas Perfil, IReadOnlyList<FilaEtiquetaDto> Filas, int Version=1);

    public async Task<ServiceResult<LoteEtiquetasDto>> PrepararAsync(IReadOnlyList<CopiasEtiquetaInput> productos, PerfilEtiquetas perfil, string clave, CancellationToken ct=default)
    {
        if(await acceso.ObtenerAsync(ct) is not {} actor) return ServiceResult<LoteEtiquetasDto>.Failure("Acceso requerido.");
        if(!FinanzasService.ClaveValida(clave) || productos.Count is <1 or >500
            || productos.Select(x=>x.ProductoId).Distinct().Count()!=productos.Count)
            return ServiceResult<LoteEtiquetasDto>.Failure("Selecciona entre 1 y 500 productos distintos.");
        if(productos.Any(x=>x.Copias is <1 or >1000))
            return ServiceResult<LoteEtiquetasDto>.Failure("Las copias deben ser números enteros entre 1 y 1000 por producto.");
        if(!DisenoEtiquetas.PerfilValido(perfil)) return ServiceResult<LoteEtiquetasDto>.Failure("Perfil inválido: ancho 20–200 mm, alto 25–150 mm, margen 1–5 mm y 203/300/600 dpi.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        // Mantiene la huella anterior para recuperar comandos ya confirmados, sin reescribir su resultado histórico.
        var huella=FinanzasService.Huella(new{Operacion="etiquetas",productos,perfil,actor.UsuarioId});
        var previo=await db.ComandosFinancieros.AsNoTracking().SingleOrDefaultAsync(x=>x.Clave==clave,ct);
        if(previo is not null)
            return previo.Huella==huella ? await ObtenerCoreAsync(JsonSerializer.Deserialize<LoteEtiquetasDto>(previo.Resultado)!.Id,true,ct)
                : ServiceResult<LoteEtiquetasDto>.Failure("Clave usada con otro contenido.");
        var ids=productos.Select(x=>x.ProductoId).ToArray();
        var entidades=await db.Productos.AsNoTracking().Where(x=>ids.Contains(x.Id)).OrderBy(x=>x.Nombre).ThenBy(x=>x.Id).ToListAsync(ct);
        if(entidades.Any(x=>x.Archivado)) return ServiceResult<LoteEtiquetasDto>.Failure("No se pueden preparar etiquetas de productos archivados.");
        if(entidades.Count!=productos.Count) return ServiceResult<LoteEtiquetasDto>.Failure("Algún producto ya no existe.");
        if(entidades.Any(p=>string.IsNullOrWhiteSpace(p.Nombre))) return ServiceResult<LoteEtiquetasDto>.Failure("Completa el nombre de todos los productos antes de preparar etiquetas.");
        var extras=await db.VinculosVariantes.AsNoTracking().Where(x=>ids.Contains(x.ProductoId)).ToDictionaryAsync(x=>x.ProductoId,x=>x.AtributosJson,ct);
        foreach(var p in entidades)
            if(await HayColisionAsync(p,ct)) return ServiceResult<LoteEtiquetasDto>.Failure("Código ambiguo: resuelve la colisión antes de imprimir.");
        // Una fila por Producto; la cantidad se conserva en el snapshot para vincularla en NIIMBOT.
        var copias=productos.ToDictionary(x=>x.ProductoId,x=>x.Copias);
        var filas=entidades.Select(p=>new FilaEtiquetaDto(p.Id,p.Nombre,p.CodigoInterno,p.PrecioSugerido,copias[p.Id],AtributosEtiquetas.Describir(p,extras.GetValueOrDefault(p.Id)))).ToArray();
        var lote=new LoteEtiquetas{Id=Guid.NewGuid(),ContenidoJson=JsonSerializer.Serialize(new Datos(perfil,filas,2)),UsuarioId=actor.UsuarioId,CreadoUtc=reloj.GetUtcNow().UtcDateTime};
        db.LotesEtiquetas.Add(lote);
        var resultado=Anotar(new(lote.Id,lote.CreadoUtc,null,perfil,filas,filas.Sum(x=>x.Copias),false,2),true);
        db.ComandosFinancieros.Add(new(){Clave=clave,Huella=huella,Resultado=JsonSerializer.Serialize(resultado),UsuarioId=actor.UsuarioId,RegistradoUtc=lote.CreadoUtc});
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return ServiceResult<LoteEtiquetasDto>.Ok(resultado);
    }

    public Task<ServiceResult<LoteEtiquetasDto>> ObtenerAsync(Guid id,CancellationToken ct=default) => ObtenerCoreAsync(id,true,ct);

    private async Task<ServiceResult<LoteEtiquetasDto>> ObtenerCoreAsync(Guid id,bool medir,CancellationToken ct)
    {
        if(await acceso.ObtenerAsync(ct) is null) return ServiceResult<LoteEtiquetasDto>.Failure("Acceso requerido.");
        var lote=await db.LotesEtiquetas.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
        if(lote is null) return ServiceResult<LoteEtiquetasDto>.Failure("Lote no encontrado.");
        var datos=JsonSerializer.Deserialize<Datos>(lote.ContenidoJson)!;
        var ids=datos.Filas.Select(x=>x.ProductoId).ToArray();
        var actuales=await db.Productos.AsNoTracking().Where(x=>ids.Contains(x.Id)).ToDictionaryAsync(x=>x.Id,ct);
        var extras=await db.VinculosVariantes.AsNoTracking().Where(x=>ids.Contains(x.ProductoId)).ToDictionaryAsync(x=>x.ProductoId,x=>x.AtributosJson,ct);
        var desactualizado=datos.Version<2 || datos.Filas.Any(x=>!actuales.TryGetValue(x.ProductoId,out var p)
            || p.Archivado || p.PrecioSugerido!=x.Precio || p.Nombre!=x.Nombre || p.CodigoInterno!=x.Codigo
            || AtributosEtiquetas.Describir(p,extras.GetValueOrDefault(p.Id))!=x.Atributos);
        return ServiceResult<LoteEtiquetasDto>.Ok(Anotar(new(lote.Id,lote.CreadoUtc,lote.ImpresoUtc,datos.Perfil,datos.Filas,
            datos.Filas.Sum(x=>x.Copias),desactualizado,datos.Version),medir));
    }

    private static LoteEtiquetasDto Anotar(LoteEtiquetasDto lote,bool medir) => !medir?lote:lote with
    {
        Filas=lote.Filas.Select(f=>f with{ErrorDiseno=DisenoEtiquetas.Crear(f,lote.Perfil).ErrorMessage}).ToArray()
    };

    private async Task<bool> HayColisionAsync(Producto p,CancellationToken ct) =>
        await db.Productos.AnyAsync(x=>x.Id!=p.Id&&(x.CodigoInterno==p.CodigoInterno||x.CodigoBarras==p.CodigoInterno),ct)
        || await db.CodigosAnterioresProducto.AnyAsync(x=>x.ProductoId!=p.Id&&x.CodigoAnterior==p.CodigoInterno,ct);

    public async Task<ServiceResult<ArchivoInformeDto>> ExportarAsync(Guid id,string formato,CancellationToken ct=default)
    {
        var r=await ObtenerCoreAsync(id,false,ct);
        if(!r.IsSuccess) return ServiceResult<ArchivoInformeDto>.Failure(r.ErrorMessage!);
        var lote=r.Value!;
        if(lote.Desactualizado) return ServiceResult<ArchivoInformeDto>.Failure("El lote conserva datos o formato anteriores. Prepara una versión actualizada; el original se mantiene en el historial.");
        foreach(var fila in lote.Filas)
        {
            var producto=new Producto{Id=fila.ProductoId,CodigoInterno=fila.Codigo};
            if(await HayColisionAsync(producto,ct)) return ServiceResult<ArchivoInformeDto>.Failure("Código ambiguo: no se puede exportar este lote.");
        }
        if(formato=="xlsx")
        {
            var rows=lote.Filas.Select(x=>new object?[]{x.Nombre,x.Atributos,x.Precio>0?"Q"+x.Precio.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture):"Consultar precio",x.Codigo,x.Copias}).ToArray();
            return ServiceResult<ArchivoInformeDto>.Ok(InformeArchivos.ExcelEtiquetas(["Nombre","Atributos","Precio","CodigoInterno","Copias"],rows));
        }
        if(formato!="pdf") return ServiceResult<ArchivoInformeDto>.Failure("Formato inválido.");
        var planes=new List<DisenoEtiqueta>();
        foreach(var fila in lote.Filas)
        {
            var plan=DisenoEtiquetas.Crear(fila,lote.Perfil);
            if(!plan.IsSuccess) return ServiceResult<ArchivoInformeDto>.Failure(plan.ErrorMessage!);
            planes.Add(plan.Value!);
        }
        using var memoria=new MemoryStream();
        // Skia redondea MediaBox a su rejilla interna. 2540 dpi conserva centésimas de mm.
        // Texto/barras siguen siendo vectoriales; los módulos se calculan con el dpi del perfil.
        using(var pdf=SKDocument.CreatePdf(memoria,new SKDocumentPdfMetadata { RasterDpi=2540 }))
        {
            foreach(var plan in planes){var canvas=pdf.BeginPage(plan.Ancho,plan.Alto);DisenoEtiquetas.Dibujar(canvas,plan);pdf.EndPage();}
            pdf.Close();
        }
        return ServiceResult<ArchivoInformeDto>.Ok(new("etiquetas.pdf","application/pdf",memoria.ToArray()));
    }

    public async Task<ServiceResult<ArchivoInformeDto>> VistaPreviaAsync(Guid id,int productoId,CancellationToken ct=default)
    {
        var r=await ObtenerCoreAsync(id,false,ct);
        if(!r.IsSuccess) return ServiceResult<ArchivoInformeDto>.Failure(r.ErrorMessage!);
        if(r.Value!.Desactualizado) return ServiceResult<ArchivoInformeDto>.Failure("Actualiza el lote antes de preparar su impresión.");
        var fila=r.Value.Filas.SingleOrDefault(x=>x.ProductoId==productoId);
        if(fila is null) return ServiceResult<ArchivoInformeDto>.Failure("Producto no incluido en el lote.");
        var plan=DisenoEtiquetas.Crear(fila,r.Value.Perfil);
        return plan.IsSuccess ? ServiceResult<ArchivoInformeDto>.Ok(new("etiqueta.svg","image/svg+xml",Encoding.UTF8.GetBytes(DisenoEtiquetas.Svg(plan.Value!,r.Value.Perfil))))
            : ServiceResult<ArchivoInformeDto>.Failure(plan.ErrorMessage!);
    }

    public async Task<ServiceResult> ConfirmarImpresionAsync(Guid id,CancellationToken ct=default)
    {
        var r=await ObtenerCoreAsync(id,false,ct);
        if(!r.IsSuccess || r.Value!.Desactualizado) return ServiceResult.Failure(r.ErrorMessage??"Prepara una versión actualizada antes de confirmar su impresión.");
        var actor=(await acceso.ObtenerAsync(ct))!;
        var lote=await db.LotesEtiquetas.SingleAsync(x=>x.Id==id,ct);
        if(lote.ImpresoUtc is null){lote.ImpresoUtc=reloj.GetUtcNow().UtcDateTime;lote.ImpresoPor=actor.UsuarioId;await db.SaveChangesAsync(ct);}
        return ServiceResult.Ok();
    }
}
