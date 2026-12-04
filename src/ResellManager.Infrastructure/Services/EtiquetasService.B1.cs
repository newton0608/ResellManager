using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Common;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using SkiaSharp;

namespace ResellManager.Infrastructure.Services;

public sealed partial class EtiquetasService
{
    private static string ClaveB1(Guid id)=>$"etiquetas-b1:{id:N}";
    private static bool PerfilB1(LoteEtiquetasDto lote)=>lote.Perfil is {AnchoMm:50,AltoMm:30,Dpi:203}
        && lote.Total is >=1 and <=65535 && !lote.Desactualizado;

    public async Task<ServiceResult<IReadOnlyList<CopiasEtiquetaInput>>> CopiasPorExistenciasAsync(IReadOnlyList<int> productos,CancellationToken ct=default)
    {
        if(await acceso.ObtenerAsync(ct) is null)return ServiceResult<IReadOnlyList<CopiasEtiquetaInput>>.Failure("Acceso requerido.");
        if(productos.Count is <1 or >500 || productos.Distinct().Count()!=productos.Count)
            return ServiceResult<IReadOnlyList<CopiasEtiquetaInput>>.Failure("Selecciona entre 1 y 500 productos distintos.");
        if(await db.Productos.CountAsync(p=>productos.Contains(p.Id),ct)!=productos.Count)
            return ServiceResult<IReadOnlyList<CopiasEtiquetaInput>>.Failure("Algún producto ya no existe.");
        // Mismo criterio de inventario libre que la venta: físico, disponible y sin reserva.
        var cantidades=await db.UnidadesInventario.AsNoTracking()
            .Where(u=>productos.Contains(u.ProductoId) && u.Estado==EstadoUnidadInventario.Disponible
                && u.DetallePedidoReservaId==null && u.FechaIngreso!=null)
            .GroupBy(u=>u.ProductoId).Select(g=>new{Id=g.Key,Cantidad=g.Count()}).ToDictionaryAsync(x=>x.Id,x=>x.Cantidad,ct);
        return ServiceResult<IReadOnlyList<CopiasEtiquetaInput>>.Ok(productos.Select(id=>new CopiasEtiquetaInput(id,cantidades.GetValueOrDefault(id))).ToArray());
    }

    public async Task<ServiceResult<LoteB1Dto>> PrepararB1Async(Guid id,decimal x=0,decimal y=0,CancellationToken ct=default)
    {
        if(x is <-5 or >5 || y is <-5 or >5)return ServiceResult<LoteB1Dto>.Failure("Desplazamientos entre -5 y 5 mm.");
        var r=await ObtenerCoreAsync(id,false,ct);
        if(!r.IsSuccess)return ServiceResult<LoteB1Dto>.Failure(r.ErrorMessage!);
        var lote=r.Value!;
        if(!PerfilB1(lote))return ServiceResult<LoteB1Dto>.Failure("La B1 requiere un lote actualizado de 50 × 30 mm a 203 dpi, con un máximo de 65535 etiquetas.");
        var filas=new List<ImagenB1Dto>();
        foreach(var fila in lote.Filas)
        {
            ct.ThrowIfCancellationRequested();
            if(await HayColisionAsync(new(){Id=fila.ProductoId,CodigoInterno=fila.Codigo},ct))
                return ServiceResult<LoteB1Dto>.Failure("Código ambiguo: resuelve la colisión antes de imprimir.");
            var imagen=RasterB1(fila,lote.Perfil,x,y);
            if(!imagen.IsSuccess)return ServiceResult<LoteB1Dto>.Failure(imagen.ErrorMessage!);
            filas.Add(new(fila.ProductoId,fila.Nombre,fila.Copias,Convert.ToBase64String(imagen.Value!)));
        }
        var iniciado=await db.ComandosFinancieros.AnyAsync(c=>c.Clave==ClaveB1(id),ct);
        return ServiceResult<LoteB1Dto>.Ok(new(id,lote.Total,384,240,203,iniciado,filas));
    }

    // Usa la misma composición, fuentes y módulos de barras que SVG/PDF. No comprime a 384.
    private static ServiceResult<byte[]> RasterB1(FilaEtiquetaDto fila,PerfilEtiquetas perfil,decimal x,decimal y)
    {
        var plan=DisenoEtiquetas.Crear(fila,perfil);
        if(!plan.IsSuccess)return ServiceResult<byte[]>.Failure(plan.ErrorMessage!);
        const float escala=203f/72f;
        var dx=-8+(int)Math.Round(x*203m/25.4m,MidpointRounding.AwayFromZero);
        var dy=(int)Math.Round(y*203m/25.4m,MidpointRounding.AwayFromZero);
        var barras=plan.Value!.Barras;
        // Conserva al menos diez módulos (20 puntos) de silencio a cada lado del Code128.
        if(barras.Min(b=>b.X)*escala+dx<20 || barras.Max(b=>b.X+b.Ancho)*escala+dx>364)
            return ServiceResult<byte[]>.Failure($"El desplazamiento recorta la zona silenciosa del código de «{fila.Nombre}».");
        using var original=new SKBitmap(400,240);
        using(var canvas=new SKCanvas(original)){canvas.Scale(escala);DisenoEtiquetas.Dibujar(canvas,plan.Value);}
        using var salida=new SKBitmap(384,240);salida.Erase(SKColors.White);
        for(var yy=0;yy<240;yy++)for(var xx=0;xx<400;xx++)
        {
            var c=original.GetPixel(xx,yy);
            if((299*c.Red+587*c.Green+114*c.Blue)/1000>=128)continue;
            var destinoX=xx+dx;var destinoY=yy+dy;
            if(destinoX is <0 or >=384 || destinoY is <0 or >=240)
                return ServiceResult<byte[]>.Failure($"El desplazamiento recorta contenido de «{fila.Nombre}». Reduce el ajuste.");
            salida.SetPixel(destinoX,destinoY,SKColors.Black);
        }
        using var imagen=SKImage.FromBitmap(salida);using var png=imagen.Encode(SKEncodedImageFormat.Png,100);
        return ServiceResult<byte[]>.Ok(png.ToArray());
    }

    public async Task<ServiceResult> ReclamarImpresionB1Async(Guid id,AjustesB1 ajustes,CancellationToken ct=default)
    {
        if(ajustes.Densidad is <1 or >5 || ajustes.X is <-5 or >5 || ajustes.Y is <-5 or >5)
            return ServiceResult.Failure("Densidad 1–5 y desplazamientos entre -5 y 5 mm.");
        // Revalida datos, geometría y recortes antes de registrar un intento irreversible.
        var preparado=await PrepararB1Async(id,ajustes.X,ajustes.Y,ct);
        if(!preparado.IsSuccess)return ServiceResult.Failure(preparado.ErrorMessage!);
        if(preparado.Value!.IntentoRegistrado)return ServiceResult.Failure("Este lote ya tiene un intento de impresión. Comprueba las etiquetas antes de preparar otro lote; no se reenviará automáticamente.");
        var actor=(await acceso.ObtenerAsync(ct))!;
        var comando=new ComandoFinanciero{Clave=ClaveB1(id),UsuarioId=actor.UsuarioId,RegistradoUtc=reloj.GetUtcNow().UtcDateTime,
            Huella=FinanzasService.Huella(new{Operacion="impresion-b1",id,ajustes}),
            Resultado=JsonSerializer.Serialize(new{Lote=id,Estado="Intento registrado; resultado físico pendiente",ajustes})};
        db.ComandosFinancieros.Add(comando);
        try{await db.SaveChangesAsync(ct);return ServiceResult.Ok();}
        catch(DbUpdateException){db.Entry(comando).State=EntityState.Detached;return ServiceResult.Failure("No se pudo reservar el intento. No se enviará a la impresora; comprueba si otro dispositivo ya inició este lote.");}
    }
}
