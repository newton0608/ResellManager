using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;

namespace ResellManager.Infrastructure.Services;

public sealed class ProductoGestionService(ResellManagerDbContext db, ICuentaOperativa acceso,
    TimeProvider reloj, IAlmacenamientoImagenesProducto almacenamiento, ILogger<ProductoGestionService> logger)
    : IProductoGestionService
{
    private static bool SeleccionValida(IReadOnlyList<int> ids) => ids.Count is >= 1 and <= 500
        && ids.All(x => x > 0) && ids.Distinct().Count() == ids.Count;

    public async Task<ServiceResult<IReadOnlyList<ProductoDto>>> AlcanceAsync(int id, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<IReadOnlyList<ProductoDto>>.Failure("Acceso requerido.");
        var grupo = await db.VinculosVariantes.AsNoTracking().Where(x => x.ProductoId == id)
            .Select(x => (Guid?)x.GrupoId).SingleOrDefaultAsync(ct);
        var ids = grupo.HasValue ? await db.VinculosVariantes.AsNoTracking()
            .Where(x => x.GrupoId == grupo && !x.Producto.Archivado).Select(x => x.ProductoId).ToListAsync(ct) : [id];
        if (!ids.Contains(id)) ids.Insert(0, id);
        var productos = new List<ProductoDto>();
        foreach (var miembro in ids)
        {
            var p = await new ProductoService(db).ObtenerPorIdAsync(miembro, ct);
            if (p.IsSuccess) productos.Add(p.Value!);
        }
        return ServiceResult<IReadOnlyList<ProductoDto>>.Ok(productos);
    }

    public async Task<ServiceResult<IReadOnlyList<ProductoElegibilidad>>> RevisarAsync(IReadOnlyList<int> ids,
        AccionProducto accion, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is null) return ServiceResult<IReadOnlyList<ProductoElegibilidad>>.Failure("Acceso requerido.");
        if (!SeleccionValida(ids) || !Enum.IsDefined(accion))
            return ServiceResult<IReadOnlyList<ProductoElegibilidad>>.Failure("Selecciona entre 1 y 500 productos distintos.");
        var resultado = new List<ProductoElegibilidad>();
        foreach (var id in ids)
        {
            var p = await new ProductoService(db).ObtenerPorIdAsync(id, ct);
            if (!p.IsSuccess) return ServiceResult<IReadOnlyList<ProductoElegibilidad>>.Failure($"El producto {id} ya no existe. Recarga la selección.");
            var error = await MotivoAsync(p.Value!, accion, ct);
            resultado.Add(new(p.Value!, error is null, error ?? "Elegible"));
        }
        return ServiceResult<IReadOnlyList<ProductoElegibilidad>>.Ok(resultado);
    }

    private async Task<string?> MotivoAsync(ProductoDto p, AccionProducto accion, CancellationToken ct)
    {
        if (accion == AccionProducto.Restaurar)
        {
            if (!p.Archivado) return "El producto ya está activo.";
            if (await CodigosProducto.BarcodeOcupaIdentificadorAsync(db, p.CodigoInterno, p.Id, ct)
                || await CodigosProducto.BarcodeOcupaIdentificadorAsync(db, p.CodigoBarras, p.Id, ct)
                || await db.Productos.AnyAsync(x => x.Id != p.Id && (x.CodigoBarras == p.CodigoInterno
                    || (p.CodigoBarras != null && x.CodigoBarras == p.CodigoBarras)), ct))
                return "Existe una colisión de códigos. Resuélvela antes de restaurar.";
            return null; // Conserva grupo, atributos, fotografías y precios; no reserva ni repone stock.
        }
        if (p.Archivado && accion != AccionProducto.Eliminar) return "Producto archivado: restáuralo para operar.";
        if (accion is AccionProducto.Precio or AccionProducto.ImagenPrincipal) return null;
        if (await db.UnidadesInventario.AnyAsync(x => x.ProductoId == p.Id && x.DetallePedidoReservaId != null, ct))
            return "Tiene reservas pendientes. Libéralas antes de continuar.";
        if (await db.DetallesPedido.AnyAsync(x => x.ProductoId == p.Id
            && x.Pedido.Estado != EstadoPedido.Cancelado && x.Pedido.Estado != EstadoPedido.Completado, ct))
            return "Tiene pedidos pendientes o confirmados. Resuélvelos antes de continuar.";
        if (await db.UnidadesInventario.AnyAsync(x => x.ProductoId == p.Id
            && x.Estado != EstadoUnidadInventario.Entregada && x.Estado != EstadoUnidadInventario.Perdida, ct))
            return "Tiene existencias físicas o entregas pendientes (incluye tránsito y revisión). Resuélvelas antes de continuar.";
        if (await db.AnulacionesCF.AnyAsync(x => (x.Estado == EstadoAnulacionCF.Pendiente || x.Estado == EstadoAnulacionCF.Aprobada)
            && x.Venta.Detalles.Any(d => d.ProductoId == p.Id || (d.UnidadInventario != null && d.UnidadInventario.ProductoId == p.Id)), ct))
            return "Tiene una anulación CF pendiente. Resuélvela antes de continuar.";
        if (accion == AccionProducto.Archivar) return null;

        // Recorre las FK reales del modelo, incluyendo las que se añadan en el futuro.
        foreach (var fk in db.Model.FindEntityType(typeof(Producto))!.GetReferencingForeignKeys())
        {
            if (fk.DeclaringEntityType.ClrType == typeof(ProductoImagen) || fk.DeclaringEntityType.ClrType == typeof(VinculoVariante)) continue;
            var tabla = fk.DeclaringEntityType.GetTableName()!;
            var columna = fk.Properties.Single().GetColumnName(StoreObjectIdentifier.Table(tabla, null));
            using var comando = db.Database.GetDbConnection().CreateCommand();
            comando.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            comando.CommandText = $"SELECT EXISTS(SELECT 1 FROM \"{tabla}\" WHERE \"{columna}\" = @id)";
            var parametro = comando.CreateParameter(); parametro.ParameterName = "@id"; parametro.Value = p.Id; comando.Parameters.Add(parametro);
            var abrir = db.Database.GetDbConnection().State != System.Data.ConnectionState.Open;
            if (abrir) await db.Database.OpenConnectionAsync(ct);
            try
            {
                if (Convert.ToInt64(await comando.ExecuteScalarAsync(ct)) != 0)
                    return $"Conserva referencias en {tabla}. Debe archivarse para preservar su historial.";
            }
            finally { if (abrir) await db.Database.CloseConnectionAsync(); }
        }
        // Las etiquetas son snapshots JSON y no tienen FK al producto.
        if (await db.Database.SqlQuery<int>($"""
            SELECT EXISTS(SELECT 1 FROM LotesEtiquetas l, json_each(l.ContenidoJson, '$.Filas') fila
                WHERE json_extract(fila.value, '$.ProductoId') = {p.Id}) AS Value
            """).SingleAsync(ct) != 0)
            return "Está incluido en lotes históricos de etiquetas. Debe archivarse.";
        return null;
    }

    public async Task<ServiceResult<ProductoGestionResultado>> AplicarAsync(IReadOnlyList<ProductoSeleccion> seleccion,
        AccionProducto accion, decimal? precio, Stream? imagen, string clave, CancellationToken ct = default)
    {
        if (await acceso.ObtenerAsync(ct) is not { } actor) return Fallo("Acceso requerido.");
        var ids = seleccion.Select(x => x.Id).ToArray();
        if (!SeleccionValida(ids) || !Enum.IsDefined(accion) || !FinanzasService.ClaveValida(clave)) return Fallo("Selección o clave inválida.");
        if (accion == AccionProducto.Precio && (!precio.HasValue || precio < 0 || !FinanzasService.Moneda(precio.Value)))
            return Fallo("Introduce Q0 o mayor, con hasta dos decimales; Q0 significa Consultar precio.");
        if ((accion == AccionProducto.ImagenPrincipal) != (imagen is not null) || (accion != AccionProducto.Precio && precio.HasValue))
            return Fallo("Los datos no corresponden a la operación seleccionada.");
        using var contenido = new MemoryStream();
        if (imagen is not null)
        {
            // Mismo límite de entrada que el almacenamiento existente; limita también streams no seekable.
            var buffer = new byte[81920]; int leidos;
            while ((leidos = await imagen.ReadAsync(buffer, ct)) > 0)
            {
                if (contenido.Length + leidos > Storage.AlmacenamientoImagenesProductoLocal.TamanoMaximoBytes) return Fallo("La imagen supera el tamaño permitido.");
                await contenido.WriteAsync(buffer.AsMemory(0, leidos), ct);
            }
        }
        var huella = FinanzasService.Huella(new { Operacion = "gestion-productos-v1", seleccion, accion, precio,
            Imagen = imagen is null ? null : Convert.ToHexString(SHA256.HashData(contenido.ToArray())), actor.UsuarioId });
        var preparadas = new List<ImagenProductoPreparada>();
        var nuevas = new List<string>();
        var anteriores = new HashSet<string>();
        var terminado = false;
        var gruposAfectados = new HashSet<Guid>();
        try
        {
            // La preparación costosa de WebP/miniaturas no retiene el bloqueo de escritura SQLite.
            // Se comprueba otra vez el comando y todo el alcance dentro de la transacción.
            var recuperable = await db.ComandosFinancieros.AsNoTracking().SingleOrDefaultAsync(x => x.Clave == clave, ct);
            if (recuperable is not null) return recuperable.Huella == huella
                ? ServiceResult<ProductoGestionResultado>.Ok(JsonSerializer.Deserialize<ProductoGestionResultado>(recuperable.Resultado)!)
                : Fallo("Clave usada con otro contenido. Revisa nuevamente la operación.");
            if (accion == AccionProducto.ImagenPrincipal)
            {
                foreach (var id in ids)
                {
                    contenido.Position = 0;
                    var preparada = await almacenamiento.PrepararGaleriaAsync(contenido, ct);
                    if (!preparada.IsSuccess) return Fallo(preparada.ErrorMessage!);
                    preparadas.Add(preparada.Value!);
                }
            }
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var previo = await db.ComandosFinancieros.AsNoTracking().SingleOrDefaultAsync(x => x.Clave == clave, ct);
            if (previo is not null) return previo.Huella == huella
                ? ServiceResult<ProductoGestionResultado>.Ok(JsonSerializer.Deserialize<ProductoGestionResultado>(previo.Resultado)!)
                : Fallo("Clave usada con otro contenido. Revisa nuevamente la operación.");
            var revision = await RevisarAsync(ids, accion, ct);
            if (!revision.IsSuccess) return Fallo(revision.ErrorMessage!);
            foreach (var fila in revision.Value!)
            {
                if (!fila.Elegible) return Fallo($"{fila.Producto.CodigoInterno}: {fila.Motivo} No se modificó ningún producto.");
                if (seleccion.Single(x => x.Id == fila.Producto.Id).Version != fila.Producto.Version)
                    return Fallo($"{fila.Producto.CodigoInterno} cambió. Revisa nuevamente el alcance. No se modificó ningún producto.");
            }
            db.ChangeTracker.Clear(); // Una unidad de trabajo limpia evita reutilizar galerías obsoletas de otro flujo.
            var entidades = await db.Productos.Where(x => ids.Contains(x.Id)).Include(x => x.Imagenes).ToListAsync(ct);
            foreach (var p in entidades)
            {
                await db.Entry(p).ReloadAsync(ct);
                switch (accion)
                {
                    case AccionProducto.Precio:
                        if (p.PrecioSugerido != precio!.Value)
                        {
                            db.CambiosPrecioProducto.Add(new() { Id = Guid.NewGuid(), ProductoId = p.Id,
                                Anterior = p.PrecioSugerido, Nuevo = precio.Value, UsuarioId = actor.UsuarioId, RegistradoUtc = reloj.GetUtcNow().UtcDateTime });
                            p.PrecioSugerido = precio.Value;
                        }
                        break;
                    case AccionProducto.ImagenPrincipal:
                        var preparadaParaProducto = preparadas[Array.IndexOf(ids, p.Id)];
                        var guardada = await almacenamiento.ConfirmarAsync(preparadaParaProducto, p.Id, ct);
                        if (!guardada.IsSuccess) return Fallo(guardada.ErrorMessage!);
                        nuevas.Add(guardada.Value!.RutaRelativa);
                        var portada = p.Imagenes.SingleOrDefault(x => x.RutaRelativa == p.ImagenPrincipalRuta);
                        if (p.ImagenPrincipalRuta is not null) anteriores.Add(p.ImagenPrincipalRuta);
                        if (portada is not null) portada.RutaRelativa = guardada.Value.RutaRelativa;
                        else
                        {
                            if (p.Imagenes.Count >= 8) return Fallo($"{p.CodigoInterno}: la galería está llena. Selecciona una portada desde Editar.");
                            db.ProductoImagenes.Add(new() { ProductoId = p.Id, RutaRelativa = guardada.Value.RutaRelativa,
                                Orden = Enumerable.Range(0, 8).First(i => p.Imagenes.All(x => x.Orden != i)) });
                        }
                        p.ImagenPrincipalRuta = guardada.Value.RutaRelativa;
                        break;
                    case AccionProducto.Archivar: p.Archivado = true; break;
                    case AccionProducto.Restaurar: p.Archivado = false; break;
                    case AccionProducto.Eliminar:
                        if (p.ImagenPrincipalRuta is not null) anteriores.Add(p.ImagenPrincipalRuta);
                        foreach (var foto in p.Imagenes) anteriores.Add(foto.RutaRelativa);
                        var vinculo = await db.VinculosVariantes.SingleOrDefaultAsync(x => x.ProductoId == p.Id, ct);
                        if (vinculo is not null) { gruposAfectados.Add(vinculo.GrupoId); db.VinculosVariantes.Remove(vinculo); }
                        db.CodigosProductosRetirados.Add(new() { Codigo = p.CodigoInterno, ProductoId = p.Id,
                            UsuarioId = actor.UsuarioId, RegistradoUtc = reloj.GetUtcNow().UtcDateTime });
                        db.Productos.Remove(p);
                        break;
                }
            }
            var resultado = new ProductoGestionResultado(ids, accion);
            db.ComandosFinancieros.Add(new() { Clave = clave, Huella = huella, Resultado = JsonSerializer.Serialize(resultado),
                UsuarioId = actor.UsuarioId, RegistradoUtc = reloj.GetUtcNow().UtcDateTime });
            await db.SaveChangesAsync(ct);
            if (accion == AccionProducto.Eliminar)
            {
                // Sólo recoge grupos que quedaron vacíos al borrar, nunca desvincula al archivar.
                var grupos = await db.GruposVariantes.Where(g => gruposAfectados.Contains(g.Id) && !g.Variantes.Any()).ToListAsync(ct);
                db.GruposVariantes.RemoveRange(grupos);
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            terminado = true;
            return ServiceResult<ProductoGestionResultado>.Ok(resultado);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo confirmar el lote de productos {Clave}.", clave);
            return Fallo("No se confirmó el lote. Recarga o reintenta la misma operación; la clave evita duplicados.");
        }
        finally
        {
            if (!terminado) db.ChangeTracker.Clear();
            foreach (var temporal in preparadas)
            {
                try { if (!(await almacenamiento.EliminarTemporalAsync(temporal.IdentificadorTemporal, CancellationToken.None)).IsSuccess)
                    logger.LogError("No se pudo limpiar el temporal de un lote de productos."); }
                catch (Exception ex) { logger.LogError(ex, "No se pudo limpiar el temporal de productos."); }
            }
            // Incluso ante resultado de commit incierto, nunca borra un archivo referenciado.
            foreach (var ruta in nuevas.Concat(anteriores).Distinct()) await LimpiarSinReferenciasAsync(ruta);
        }
    }

    private async Task LimpiarSinReferenciasAsync(string ruta)
    {
        try
        {
            if (await db.Productos.AsNoTracking().AnyAsync(x => x.ImagenPrincipalRuta == ruta)
                || await db.ProductoImagenes.AsNoTracking().AnyAsync(x => x.RutaRelativa == ruta)) return;
            if (!(await almacenamiento.EliminarAsync(ruta, CancellationToken.None)).IsSuccess)
                logger.LogError("No se pudo limpiar un archivo de productos sin referencias: {Ruta}", ruta);
        }
        catch (Exception ex) { logger.LogError(ex, "Se conserva una imagen cuya referencia o limpieza no pudo verificarse."); }
    }
    private static ServiceResult<ProductoGestionResultado> Fallo(string error) => ServiceResult<ProductoGestionResultado>.Failure(error);
}
