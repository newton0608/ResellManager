using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;

namespace ResellManager.Infrastructure.Services;

public sealed partial class GrupoVariantesService(ResellManagerDbContext db, ICuentaOperativa acceso,
    IAlmacenamientoImagenesProducto almacenamiento, ILogger<GrupoVariantesService> logger, IEtiquetasService etiquetas) : IGrupoVariantesService
{
    public async Task<ServiceResult<GruposPaginaDto>> ListarAsync(string? termino = null, int pagina = 0, int? categoriaId=null, bool archivados=false, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<GruposPaginaDto>.Failure("Acceso requerido.");
        if (pagina is < 0 or > 100000) return ServiceResult<GruposPaginaDto>.Failure("Página inválida.");
        var texto = termino?.Trim().ToLowerInvariant() ?? "";
        var filas = await db.GruposVariantes.AsNoTracking()
            .Where(g=>g.Variantes.Any(v=>v.Producto.Archivado==archivados&&(!categoriaId.HasValue||v.Producto.CategoriaId==categoriaId)))
            .Where(g => g.Nombre.ToLower().Contains(texto)||g.Variantes.Any(v=>v.Producto.Archivado==archivados&&(v.Producto.Nombre.ToLower().Contains(texto)||v.Producto.CodigoInterno.ToLower().Contains(texto)||v.Producto.Marca!=null&&v.Producto.Marca.ToLower().Contains(texto)||v.Producto.Modelo!=null&&v.Producto.Modelo.ToLower().Contains(texto))))
            .OrderBy(g => g.Nombre).ThenBy(g => g.Id).Skip(pagina * 20).Take(21)
            .Select(g => new GrupoResumenDto(g.Id, g.Nombre, g.Variantes.Count(v=>v.Producto.Archivado==archivados))).ToArrayAsync(ct);
        return ServiceResult<GruposPaginaDto>.Ok(new(filas.Take(20).ToArray(), filas.Length > 20));
    }
    public async Task<ServiceResult<IReadOnlyList<MiembroVarianteDto>>> SeleccionAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Acceso requerido.");
        if (ids.Count is <1 or >500 || ids.Distinct().Count()!=ids.Count) return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Selecciona entre 1 y 500 productos distintos.");
        var filas=await MiembrosAsync(db.Productos.Where(p=>ids.Contains(p.Id)&&!p.Archivado),ct);
        return filas.Count==ids.Count ? ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Ok(filas) : ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Hay productos archivados o inexistentes. Revisa la selección.");
    }
    public async Task<ServiceResult<GrupoEdicionDto>> ObtenerAsync(Guid id, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<GrupoEdicionDto>.Failure("Acceso requerido.");
        return await LeerAsync(id, ct);
    }
    private async Task<ServiceResult<GrupoEdicionDto>> LeerAsync(Guid id, CancellationToken ct)
    {
        var nombre = await db.GruposVariantes.AsNoTracking().Where(x => x.Id == id).Select(x => x.Nombre).SingleOrDefaultAsync(ct);
        if (nombre is null) return ServiceResult<GrupoEdicionDto>.Failure("El grupo ya no existe. Recarga la selección.");
        var miembros = await MiembrosAsync(db.Productos.Where(p => db.VinculosVariantes.Any(v => v.GrupoId == id && v.ProductoId == p.Id)), ct);
        var revision = FinanzasService.Huella(new { id, nombre, miembros = miembros.Select(x => new { x.Producto.Id, x.Producto.Version, x.Atributos, x.GrupoId }).OrderBy(x => x.Id) });
        return ServiceResult<GrupoEdicionDto>.Ok(new(id, nombre, revision, miembros));
    }
    public async Task<ServiceResult<GrupoEdicionDto?>> PorProductoAsync(int id, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<GrupoEdicionDto?>.Failure("Acceso requerido.");
        var grupo = await db.VinculosVariantes.AsNoTracking().Where(x => x.ProductoId == id && !x.Producto.Archivado).Select(x => (Guid?)x.GrupoId).SingleOrDefaultAsync(ct);
        if (grupo is null) return ServiceResult<GrupoEdicionDto?>.Ok(null);
        var r = await LeerAsync(grupo.Value, ct);
        return r.IsSuccess ? ServiceResult<GrupoEdicionDto?>.Ok(r.Value) : ServiceResult<GrupoEdicionDto?>.Failure(r.ErrorMessage!);
    }
    // Una proyección de maestros + una consulta de vínculos por página, sin consultas por producto ni carga de unidades.
    private async Task<IReadOnlyList<MiembroVarianteDto>> MiembrosAsync(IQueryable<Producto> query, CancellationToken ct)
    {
        var datos = await query.AsNoTracking().OrderBy(p => p.Nombre).ThenBy(p => p.Id).Select(p => new
        {
            Producto = new ProductoDto(p.Id,p.CodigoInterno,p.CodigoBarras,p.Nombre,p.Descripcion,p.Marca,p.Modelo,p.Color,p.Talla,p.PrecioSugerido,p.CategoriaId,p.Categoria.Nombre,p.ContenidoMl,p.PesoGramos,p.Presentacion,p.ImagenPrincipalRuta)
            { EsCalzado=p.Categoria.TipoProducto==TipoProductoCategoria.Calzado||p.Categoria.CategoriaPadre!=null&&p.Categoria.CategoriaPadre.TipoProducto==TipoProductoCategoria.Calzado, TipoTalla=p.TipoTalla, TallaHombre=p.TallaHombre,TallaMujer=p.TallaMujer,Archivado=p.Archivado,Version=p.Version }
        }).ToArrayAsync(ct);
        var ids = datos.Select(x => x.Producto.Id).ToArray();
        var vinculos = await db.VinculosVariantes.AsNoTracking().Where(v => ids.Contains(v.ProductoId)).Select(v=>new{v.ProductoId,v.GrupoId,v.AtributosJson,NombreGrupo=v.Grupo.Nombre}).ToDictionaryAsync(v => v.ProductoId, ct);
        var copias = new Dictionary<int,int>();
        foreach(var lote in ids.Chunk(500))
        {
            var r=await etiquetas.CopiasPorExistenciasAsync(lote,ct);
            if(!r.IsSuccess)throw new InvalidOperationException(r.ErrorMessage);
            foreach(var fila in r.Value!)copias[fila.ProductoId]=fila.Copias;
        }
        return datos.Select(x => new MiembroVarianteDto(x.Producto with {GrupoId=vinculos.GetValueOrDefault(x.Producto.Id)?.GrupoId}, copias.GetValueOrDefault(x.Producto.Id),
            string.Join(" · ", new[] { x.Producto.TallaVisible is {} t ? "Talla: " + t : null, x.Producto.Color is {} c ? "Color: " + c : null, x.Producto.Presentacion }.Where(v => v is not null))
                + (vinculos.TryGetValue(x.Producto.Id, out var v) && v.AtributosJson != "{}" ? " · " + string.Join(" · ",(JsonSerializer.Deserialize<Dictionary<string,string>>(v.AtributosJson)??[]).Select(a=>a.Key+": "+a.Value)) : ""),
            vinculos.GetValueOrDefault(x.Producto.Id)?.GrupoId) {NombreGrupo=vinculos.GetValueOrDefault(x.Producto.Id)?.NombreGrupo}).ToArray();
    }
    internal static string Firma(Producto p, string extras = "{}")
    {
        var calzado=p.Categoria is not null ? p.Categoria.TipoProducto==TipoProductoCategoria.Calzado||p.Categoria.CategoriaPadre?.TipoProducto==TipoProductoCategoria.Calzado : p.EsCalzado;
        var talla=p.TipoTalla==TipoTallaCalzado.Convencional&&calzado?TallasCalzado.Normalizar(p.Talla):TallasCalzado.Mostrar(p);
        return ProductoOperacionesService.Firma(ProductoOperacionesService.Combinar(JsonSerializer.Deserialize<Dictionary<string,string>>(extras) ?? [],p.Color,talla,p.Presentacion,p.ContenidoMl,p.PesoGramos,p.TipoTalla));
    }

    public async Task<ServiceResult<GrupoEdicionDto>> GuardarAsync(Guid? id, string? revision, string nombre, IReadOnlyList<ProductoSeleccion> miembros, string? clave=null, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is not {} actor) return ServiceResult<GrupoEdicionDto>.Failure("Acceso requerido.");
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 150 || miembros.Count is < 1 or > 500 || miembros.Select(x => x.Id).Distinct().Count() != miembros.Count)
            return ServiceResult<GrupoEdicionDto>.Failure("Indica nombre y entre 1 y 500 miembros distintos. Para vaciar usa Disolver grupo.");
        if(clave is not null&&!FinanzasService.ClaveValida(clave))return ServiceResult<GrupoEdicionDto>.Failure("Clave inválida.");
        var huella=FinanzasService.Huella(new {operacion="guardar-grupo",id,revision,nombre,miembros=miembros.OrderBy(p=>p.Id),actor.UsuarioId});
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            if(clave is not null)
            {
                var anterior=await db.ComandosFinancieros.AsNoTracking().SingleOrDefaultAsync(c=>c.Clave==clave,ct);
                if(anterior is not null)return anterior.Huella==huella?ServiceResult<GrupoEdicionDto>.Ok(JsonSerializer.Deserialize<GrupoEdicionDto>(anterior.Resultado)!):ServiceResult<GrupoEdicionDto>.Failure("Clave usada con otro contenido.");
            }
            if (id.HasValue)
            {
                var actual = await LeerAsync(id.Value, ct);
                if (!actual.IsSuccess || actual.Value!.Revision != revision) return ServiceResult<GrupoEdicionDto>.Failure("El grupo o sus productos cambiaron. Recarga antes de confirmar.");
            }
            var ids = miembros.Select(x => x.Id).ToArray();
            var productos = await db.Productos.AsNoTracking().Include(p=>p.Categoria).ThenInclude(c=>c.CategoriaPadre).Where(x => ids.Contains(x.Id)).ToArrayAsync(ct);
            if (productos.Length != ids.Length || productos.Any(p => miembros.Single(x => x.Id == p.Id).Version != p.Version))
                return ServiceResult<GrupoEdicionDto>.Failure("Un producto cambió o ya no existe. Recarga antes de confirmar.");
            var enlaces = await db.VinculosVariantes.Where(x => ids.Contains(x.ProductoId) || x.GrupoId == id).ToArrayAsync(ct);
            if (enlaces.Any(x => ids.Contains(x.ProductoId) && x.GrupoId != id)) return ServiceResult<GrupoEdicionDto>.Failure("Hay miembros de otro grupo. Desvincúlalos explícitamente primero.");
            if (productos.Any(p => p.Archivado && !enlaces.Any(v => v.ProductoId == p.Id && v.GrupoId == id))) return ServiceResult<GrupoEdicionDto>.Failure("No se pueden agregar productos archivados.");
            var firmas = productos.Select(p => Firma(p,enlaces.SingleOrDefault(v => v.ProductoId == p.Id)?.AtributosJson ?? "{}")).ToArray();
            if (firmas.Distinct().Count() != firmas.Length) return ServiceResult<GrupoEdicionDto>.Failure("Dos miembros tienen la misma identidad de talla/color/atributos. Corrígelos antes de vincular.");
            GrupoVariantes grupo;
            if (id.HasValue) grupo = await db.GruposVariantes.SingleAsync(x => x.Id == id, ct);
            else { grupo = new() { Id = Guid.NewGuid() }; db.GruposVariantes.Add(grupo); }
            grupo.Nombre = nombre.Trim();
            db.VinculosVariantes.RemoveRange(enlaces.Where(x => x.GrupoId == id && !ids.Contains(x.ProductoId)));
            // Libera las firmas retiradas antes de insertar nuevas; la transacción mantiene atomicidad.
            await db.SaveChangesAsync(ct);
            foreach (var p in productos)
                if (!enlaces.Any(v => v.ProductoId == p.Id)) db.VinculosVariantes.Add(new() { ProductoId = p.Id, GrupoId = grupo.Id, Firma = Firma(p) });
            await db.SaveChangesAsync(ct);
            var resultado=await LeerAsync(grupo.Id,ct);
            if(!resultado.IsSuccess)return resultado;
            if(clave is not null)
            {
                db.ComandosFinancieros.Add(new(){Clave=clave,Huella=huella,Resultado=JsonSerializer.Serialize(resultado.Value),UsuarioId=actor.UsuarioId,RegistradoUtc=DateTime.UtcNow});
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return resultado;
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException)
        { logger.LogWarning(ex,"Conflicto al guardar grupo de variantes."); return ServiceResult<GrupoEdicionDto>.Failure("No se confirmó el grupo. Recarga para revisar concurrencia o identidades duplicadas."); }
        finally { db.ChangeTracker.Clear(); }
    }
    public async Task<ServiceResult> DisolverAsync(Guid id, string revision, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult.Failure("Acceso requerido.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
        var actual = await LeerAsync(id, ct);
        if (!actual.IsSuccess || actual.Value!.Revision != revision) return ServiceResult.Failure("El grupo cambió. Recarga antes de disolver.");
        var vinculos = await db.VinculosVariantes.Where(x => x.GrupoId == id).ToArrayAsync(ct);
        db.VinculosVariantes.RemoveRange(vinculos); await db.SaveChangesAsync(ct);
        db.GruposVariantes.Remove(await db.GruposVariantes.SingleAsync(x => x.Id == id, ct));
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); db.ChangeTracker.Clear(); return ServiceResult.Ok();
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException)
        { logger.LogWarning(ex,"Conflicto al disolver grupo."); return ServiceResult.Failure("No se confirmó la disolución. Recarga el grupo."); }
        finally { db.ChangeTracker.Clear(); }
    }

    public async Task<ServiceResult<IReadOnlyList<MiembroVarianteDto>>> SugerirAsync(int productoId, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Acceso requerido.");
        var origen = await db.Productos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == productoId && !x.Archivado, ct);
        if (origen is null) return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Producto no disponible.");
        return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Ok(await MiembrosAsync(db.Productos.Where(x => !x.Archivado && x.Id != productoId &&
            (x.Nombre == origen.Nombre || origen.Marca != null && origen.Modelo != null && x.Marca == origen.Marca && x.Modelo == origen.Modelo)).Take(20), ct));
    }
    public async Task<ServiceResult<IReadOnlyList<MiembroVarianteDto>>> ValidarEtiquetasAsync(SeleccionVariantesEtiquetas seleccion, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Acceso requerido.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var grupo = await LeerAsync(seleccion.GrupoId, ct);
        if (!grupo.IsSuccess || grupo.Value!.Revision != seleccion.Revision) return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("El grupo cambió. Vuelve a abrir las variantes.");
        if (seleccion.Variantes.Count is < 1 or > 500 || seleccion.Variantes.Select(v => v.ProductoId).Distinct().Count() != seleccion.Variantes.Count || seleccion.Variantes.Any(x => x.Copias is < 1 or > 1000))
            return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Selecciona variantes distintas y de 1 a 1000 copias por variante.");
        var miembros = grupo.Value!.Miembros.Where(x => seleccion.Variantes.Any(v => v.ProductoId == x.Producto.Id) && !x.Producto.Archivado).ToArray();
        if (miembros.Length != seleccion.Variantes.Count) return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Failure("Una variante fue archivada o retirada del grupo. Recarga.");
        return ServiceResult<IReadOnlyList<MiembroVarianteDto>>.Ok(miembros);
    }
    public async Task<ServiceResult<IReadOnlyList<ProductoDto>>> CrearVariantesAsync(CrearVariantesInput input, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is not {} actor) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("Acceso requerido.");
        var huella = FinanzasService.Huella(new { operacion="crear-variantes", input=input with {Datos=input.Datos with {EsCalzado=false}}, actor.UsuarioId });
        if(FinanzasService.ClaveValida(input.Clave)&&await RecuperarAsync(input.Clave,huella,ct) is {} previo)return previo;
        var esCalzado=await db.Categorias.AsNoTracking().AnyAsync(c=>c.Id==input.Datos.CategoriaId&&(c.TipoProducto==TipoProductoCategoria.Calzado||c.CategoriaPadre!=null&&c.CategoriaPadre.TipoProducto==TipoProductoCategoria.Calzado),ct);
        input=input with {Datos=input.Datos with {EsCalzado=esCalzado}};
        if (!esCalzado || input.Tallas.Count is < 1 or > 50 || !FinanzasService.ClaveValida(input.Clave))
            return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("Selecciona Calzado y entre 1 y 50 tallas nuevas. Clave requerida.");
        var preparadas = new List<ImagenProductoPreparada>(); var nuevas = new List<string>();
        try
        {
            // Se prepara cada copia con el mismo almacenamiento seguro (WebP + miniatura).
            // Lectura previa sin bloqueo; la versión de origen se revalida dentro de la transacción.
            var origen = await db.Productos.AsNoTracking().Include(x=>x.Imagenes).SingleOrDefaultAsync(x => x.Id == input.OrigenId, ct);
            if (origen is null || origen.Archivado) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("Origen no disponible.");
            var recuperado = await RecuperarAsync(input.Clave, huella, ct);
            if (recuperado is not null) return recuperado;
            var rutas = origen.Imagenes.OrderBy(x=>x.Orden).ThenBy(x=>x.Id).Select(x=>x.RutaRelativa).ToList();
            if (rutas.Count == 0 && origen.ImagenPrincipalRuta is {} portada) rutas.Add(portada);
            if (!input.CopiarImagenes) rutas.Clear();
            if (rutas.Count > 8) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("La galería de origen supera el máximo de ocho fotografías.");
            foreach (var talla in input.Tallas)
            {
                var datos = input.Datos with { Talla=talla.Talla, TallaHombre=talla.TallaHombre,TallaMujer=talla.TallaMujer,CodigoBarras=talla.CodigoBarras };
                if (ValidacionProducto.Errores(datos).FirstOrDefault() is {} error) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure(error);
                foreach (var ruta in rutas)
                {
                    var lectura = await almacenamiento.AbrirLecturaAsync(ruta, ct);
                    if (!lectura.IsSuccess) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("No se pudo leer una imagen del origen; no se creó ninguna variante.");
                    await using var stream = lectura.Value!.Contenido;
                    var preparada = await almacenamiento.PrepararGaleriaAsync(stream, ct);
                    if (!preparada.IsSuccess) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure(preparada.ErrorMessage!);
                    preparadas.Add(preparada.Value!);
                }
            }
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            recuperado = await RecuperarAsync(input.Clave, huella, ct);
            if (recuperado is not null) return recuperado;
            if(!await db.Categorias.AsNoTracking().AnyAsync(c=>c.Id==input.Datos.CategoriaId&&(c.TipoProducto==TipoProductoCategoria.Calzado||c.CategoriaPadre!=null&&c.CategoriaPadre.TipoProducto==TipoProductoCategoria.Calzado),ct))
                return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("La clasificación de la categoría cambió mientras se preparaban las fotografías. Recarga antes de crear variantes.");
            var actual = await db.Productos.AsNoTracking().Include(p=>p.Categoria).ThenInclude(c=>c.CategoriaPadre).SingleAsync(x=>x.Id==input.OrigenId,ct);
            if (actual.Archivado || actual.Version != input.VersionOrigen) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("El origen cambió. Recarga antes de crear variantes.");
            var enlace = await db.VinculosVariantes.AsNoTracking().SingleOrDefaultAsync(x=>x.ProductoId==input.OrigenId,ct);
            if (enlace?.GrupoId != input.GrupoId) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("El grupo de origen cambió. No se moverá automáticamente.");
            GrupoVariantes grupo;
            var firmas = new HashSet<string>(StringComparer.Ordinal);
            if (input.GrupoId is {} id)
            {
                var g = await LeerAsync(id, ct);
                if (!g.IsSuccess || g.Value!.Revision != input.RevisionGrupo) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("El grupo cambió. Recarga.");
                grupo = await db.GruposVariantes.SingleAsync(x=>x.Id==id,ct);
                var existentes = await db.VinculosVariantes.AsNoTracking().Include(x=>x.Producto).ThenInclude(p=>p.Categoria).ThenInclude(c=>c.CategoriaPadre).Where(x=>x.GrupoId==id).ToArrayAsync(ct);
                foreach (var v in existentes) firmas.Add(Firma(v.Producto,v.AtributosJson));
            }
            else
            {
                if (string.IsNullOrWhiteSpace(input.NombreGrupo) || input.NombreGrupo.Length > 150) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("Confirma el nombre del grupo nuevo.");
                grupo = new() { Id=Guid.NewGuid(),Nombre=input.NombreGrupo.Trim() }; db.GruposVariantes.Add(grupo);
                var firmaOrigen = Firma(actual); firmas.Add(firmaOrigen);
                db.VinculosVariantes.Add(new() {ProductoId=actual.Id,Grupo=grupo,Firma=firmaOrigen});
            }
            var productos = new List<ProductoDto>(); var indice = 0;
            foreach (var talla in input.Tallas)
            {
                var codigoComercial=string.IsNullOrWhiteSpace(talla.CodigoBarras)?null:talla.CodigoBarras.Trim();
                var codigoComparado=codigoComercial?.ToLowerInvariant();
                if (codigoComercial is not null && (string.Equals(codigoComercial,origen.CodigoBarras?.Trim(),StringComparison.OrdinalIgnoreCase) || await db.Productos.AnyAsync(p=>p.CodigoBarras!=null&&p.CodigoBarras.Trim().ToLower()==codigoComparado,ct)))
                    return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("El código comercial debe ser nuevo y no puede copiarse del origen.");
                var datos = input.Datos with { Talla=talla.Talla,TallaHombre=talla.TallaHombre,TallaMujer=talla.TallaMujer,CodigoBarras=codigoComercial,VersionEsperada=null };
                var servicio = new ProductoService(db,acceso);
                var creado = await servicio.CrearAsync(datos,ct);
                if (!creado.IsSuccess) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure(creado.ErrorMessage!);
                var p = await db.Productos.SingleAsync(x=>x.Id==creado.Value!.Id,ct);
                var firma = Firma(p);
                if (!firmas.Add(firma)) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("Talla/color duplicados dentro del grupo; no se creó ninguna variante.");
                db.VinculosVariantes.Add(new() {Producto=p,Grupo=grupo,Firma=firma});
                foreach (var ruta in rutas)
                {
                    var guardada = await almacenamiento.ConfirmarAsync(preparadas[indice++],p.Id,ct);
                    if (!guardada.IsSuccess) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure(guardada.ErrorMessage!);
                    nuevas.Add(guardada.Value!.RutaRelativa);
                    db.ProductoImagenes.Add(new(){Id=Guid.NewGuid(),Producto=p,RutaRelativa=guardada.Value.RutaRelativa,Orden=rutas.IndexOf(ruta)});
                    if (ruta == origen.ImagenPrincipalRuta) p.ImagenPrincipalRuta=guardada.Value.RutaRelativa;
                }
                await db.SaveChangesAsync(ct);
                productos.Add((await servicio.ObtenerPorIdAsync(p.Id,ct)).Value!);
            }
            db.ComandosFinancieros.Add(new(){Clave=input.Clave,Huella=huella,Resultado=JsonSerializer.Serialize(productos),UsuarioId=actor.UsuarioId,RegistradoUtc=DateTime.UtcNow});
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            return ServiceResult<IReadOnlyList<ProductoDto>>.Ok(productos);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            logger.LogError(ex,"No se confirmó la creación de variantes.");
            db.ChangeTracker.Clear();
            var recuperado = await RecuperarAsync(input.Clave,huella,CancellationToken.None);
            return recuperado ?? ServiceResult<IReadOnlyList<ProductoDto>>.Failure("No se confirmó la creación. Reintenta el mismo contenido o recarga antes de cambiarlo.");
        }
        finally
        {
            db.ChangeTracker.Clear();
            foreach (var preparada in preparadas)
                try { var r=await almacenamiento.EliminarTemporalAsync(preparada.IdentificadorTemporal,CancellationToken.None);if(!r.IsSuccess)logger.LogWarning("Temporal de variante pendiente de limpieza."); }
                catch (Exception ex) { logger.LogWarning(ex,"Temporal de variante pendiente de limpieza."); }
            foreach (var ruta in nuevas)
                try
                {
                    if (!await db.Productos.AsNoTracking().AnyAsync(p=>p.ImagenPrincipalRuta==ruta) && !await db.ProductoImagenes.AsNoTracking().AnyAsync(p=>p.RutaRelativa==ruta))
                    { var r=await almacenamiento.EliminarAsync(ruta,CancellationToken.None);if(!r.IsSuccess)logger.LogWarning("Imagen nueva sin referencias pendiente de limpieza."); }
                }
                catch (Exception ex) { logger.LogCritical(ex,"Se conserva una imagen de variante cuyo estado no pudo comprobarse."); }
        }
    }
    private async Task<ServiceResult<IReadOnlyList<ProductoDto>>?> RecuperarAsync(string clave,string huella,CancellationToken ct)
    {
        var comando=await db.ComandosFinancieros.AsNoTracking().SingleOrDefaultAsync(x=>x.Clave==clave,ct);
        return comando is null ? null : comando.Huella==huella
            ? ServiceResult<IReadOnlyList<ProductoDto>>.Ok(JsonSerializer.Deserialize<ProductoDto[]>(comando.Resultado)!)
            : ServiceResult<IReadOnlyList<ProductoDto>>.Failure("La clave ya se utilizó con otros datos.");
    }
}
