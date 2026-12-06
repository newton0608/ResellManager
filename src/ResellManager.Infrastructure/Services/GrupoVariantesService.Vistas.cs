using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
namespace ResellManager.Infrastructure.Services;

public sealed partial class GrupoVariantesService
{
    public async Task<ServiceResult<ContadoresGruposDto>> ContadoresAsync(CancellationToken ct=default)
    {
        if(await acceso.ObtenerAsync(ct) is null)return ServiceResult<ContadoresGruposDto>.Failure("Acceso requerido.");
        var activos=await db.Productos.CountAsync(p=>!p.Archivado,ct);
        var conGrupo=await db.VinculosVariantes.CountAsync(v=>!v.Producto.Archivado,ct);
        var grupos=await db.GruposVariantes.CountAsync(g=>g.Variantes.Any(v=>!v.Producto.Archivado),ct);
        return ServiceResult<ContadoresGruposDto>.Ok(new(activos,conGrupo,activos-conGrupo,grupos));
    }
    public async Task<ServiceResult<ExploracionProductosDto>> ExplorarAsync(ProductoFiltros filtros,string? termino=null,int? categoriaId=null,ProductoCursorDto? cursor=null,CancellationToken ct=default)
    {
        if(await acceso.ObtenerAsync(ct) is null)return ServiceResult<ExploracionProductosDto>.Failure("Acceso requerido.");
        var pagina=await new ProductoService(db).ListarFiltradosAsync(filtros,termino,categoriaId,cursor,ct);
        var ids=pagina.Items.Select(p=>p.Id).ToArray();
        var miembros=await MiembrosAsync(db.Productos.Where(p=>ids.Contains(p.Id)),ct);
        var porId=miembros.ToDictionary(m=>m.Producto.Id);
        return ServiceResult<ExploracionProductosDto>.Ok(new(pagina.Items.Select(p=>porId[p.Id] with {Producto=p}).ToArray(),pagina.HayMas,pagina.SiguienteCursor));
    }
    public async Task<ServiceResult<VistaAgrupadaDto>> VistaAgrupadaAsync(ProductoFiltros filtros,string? termino=null,int? categoriaId=null,VistaAgrupadaCursor? cursor=null,CancellationToken ct=default)
    {
        if(await acceso.ObtenerAsync(ct) is null)return ServiceResult<VistaAgrupadaDto>.Failure("Acceso requerido.");
        var contexto=FinanzasService.Huella(new {filtros,termino=termino?.Trim(),categoriaId});
        if(cursor is not null&&(cursor.Contexto!=contexto||cursor.Orden<1))return ServiceResult<VistaAgrupadaDto>.Failure("El cursor no pertenece a estos filtros.");
        var consulta=new ProductoService(db).ConsultaFiltrada(filtros,termino,categoriaId);
        var filas=consulta.Select(p=>new {p.Id,GrupoId=db.VinculosVariantes.Where(v=>v.ProductoId==p.Id).Select(v=>(Guid?)v.GrupoId).FirstOrDefault()});
        var ultimo=cursor?.Orden??0;
        var claves=await filas.GroupBy(x=>new {x.GrupoId,SoloId=x.GrupoId==null?x.Id:0})
            .Select(g=>new {g.Key.GrupoId,g.Key.SoloId,Orden=g.Min(p=>p.Id),Coincidencias=g.Count()})
            .Where(g=>g.Orden>ultimo).OrderBy(g=>g.Orden).Take(21).ToArrayAsync(ct);
        var hayMas=claves.Length>20;var pagina=claves.Take(20).ToArray();
        var grupos=pagina.Where(x=>x.GrupoId!=null).Select(x=>x.GrupoId!.Value).ToArray();var solos=pagina.Where(x=>x.GrupoId==null).Select(x=>x.SoloId).ToArray();
        // Carga acotada a los maestros de esta página y sus miembros, nunca todo el catálogo para recortar después.
        var miembros=await MiembrosAsync(db.Productos.Where(p=>p.Archivado==filtros.Archivados&&(solos.Contains(p.Id)||db.VinculosVariantes.Any(v=>v.ProductoId==p.Id&&grupos.Contains(v.GrupoId)))),ct);
        var nombres=await db.GruposVariantes.AsNoTracking().Where(g=>grupos.Contains(g.Id)).ToDictionaryAsync(g=>g.Id,g=>g.Nombre,ct);
        var maestros=new List<MaestroVisualDto>();
        foreach(var clave in pagina)
        {
            var productos=miembros.Where(m=>clave.GrupoId is {} id?m.GrupoId==id:m.Producto.Id==clave.SoloId).ToArray();
            if(productos.Length==0)continue; // Una baja concurrente se resuelve al recargar; nunca añade otros IDs.
            var portada=productos.FirstOrDefault(m=>m.Producto.ImagenPrincipalRuta!=null)?.Producto??productos[0].Producto;
            var marcas=productos.Select(m=>m.Producto.Marca).Distinct().ToArray();var categorias=productos.Select(m=>m.Producto.Categoria).Distinct().ToArray();
            maestros.Add(new(clave.GrupoId?.ToString("N")??"producto-"+clave.SoloId,clave.GrupoId,clave.GrupoId is {} grupo?nombres.GetValueOrDefault(grupo,"Grupo cambiado"):portada.Nombre,
                marcas.Length==1?marcas[0]:null,categorias.Length==1?categorias[0]:null,clave.Coincidencias,productos.Length,
                productos.Min(m=>m.Producto.PrecioSugerido),productos.Max(m=>m.Producto.PrecioSugerido),productos.Sum(m=>m.Existencias),portada));
        }
        return ServiceResult<VistaAgrupadaDto>.Ok(new(maestros,hayMas,hayMas?new(pagina[^1].Orden,contexto):null));
    }
}
