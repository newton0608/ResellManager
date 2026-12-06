using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;

namespace ResellManager.Infrastructure.Services;

public sealed class ClienteService(ResellManagerDbContext db) : IClienteService
{
    public async Task<ServiceResult<ClienteDto>> CrearAsync(
        ClienteInput input,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(input.Nombres) || string.IsNullOrWhiteSpace(input.Telefono))
            return ServiceResult<ClienteDto>.Failure("Nombres y teléfono son obligatorios.");
        var entity = new Cliente
        {
            Nombres = input.Nombres.Trim(),
            Apellidos = input.Apellidos?.Trim(),
            Telefono = input.Telefono.Trim(),
            Direccion = input.Direccion?.Trim(),
            Observaciones = input.Observaciones?.Trim(),
        };
        db.Clientes.Add(entity);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ClienteDto>.Ok(Map(entity, 0));
    }

    public async Task<ServiceResult<ClienteDto>> EditarAsync(
        int id,
        ClienteInput input,
        CancellationToken ct = default
    )
    {
        var entity = await db.Clientes.FindAsync([id], ct);
        if (entity is null)
            return ServiceResult<ClienteDto>.Failure("Cliente no encontrado.");
        if (string.IsNullOrWhiteSpace(input.Nombres) || string.IsNullOrWhiteSpace(input.Telefono))
            return ServiceResult<ClienteDto>.Failure("Nombres y teléfono son obligatorios.");
        entity.Nombres = input.Nombres.Trim();
        entity.Apellidos = input.Apellidos?.Trim();
        entity.Telefono = input.Telefono.Trim();
        entity.Direccion = input.Direccion?.Trim();
        entity.Observaciones = input.Observaciones?.Trim();
        await db.SaveChangesAsync(ct);
        return ServiceResult<ClienteDto>.Ok(Map(entity, await SaldoAsync(id, ct)));
    }

    public async Task<ServiceResult<ClienteDto>> ObtenerPorIdAsync(
        int id,
        CancellationToken ct = default
    )
    {
        var entity = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return entity is null
            ? ServiceResult<ClienteDto>.Failure("Cliente no encontrado.")
            : ServiceResult<ClienteDto>.Ok(Map(entity, await SaldoAsync(id, ct)));
    }

    public async Task<IReadOnlyList<ClienteDto>> ListarAsync(CancellationToken ct = default)
    {
        var clientes = await db
            .Clientes.AsNoTracking()
            .OrderBy(x => x.Nombres)
            .ThenBy(x => x.Apellidos)
            .ToListAsync(ct);
        return await MapConSaldosAsync(clientes, ct);
    }

    public async Task<IReadOnlyList<ClienteDto>> BuscarAsync(
        string termino,
        CancellationToken ct = default,
        int? limite = null
    )
    {
        termino = termino.Trim().ToLowerInvariant();
        var consulta = db
            .Clientes.AsNoTracking()
            .Where(x =>
                (x.Nombres + " " + (x.Apellidos ?? "")).ToLower().Contains(termino)
                || x.Telefono.Contains(termino)
            )
            .OrderByDescending(x => x.Telefono == termino)
            .ThenBy(x => x.Nombres)
            .ThenBy(x => x.Apellidos)
            .ThenBy(x => x.Id).AsQueryable();
        if (limite.HasValue) consulta = consulta.Take(Math.Clamp(limite.Value, 1, 50));
        var clientes = await consulta.ToListAsync(ct);
        return await MapConSaldosAsync(clientes, ct);
    }

    public async Task<ServiceResult<decimal>> ObtenerSaldoAsync(
        int clienteId,
        CancellationToken ct = default
    ) =>
        await db.Clientes.AnyAsync(x => x.Id == clienteId, ct)
            ? ServiceResult<decimal>.Ok(await SaldoAsync(clienteId, ct))
            : ServiceResult<decimal>.Failure("Cliente no encontrado.");

    public async Task<ServiceResult<ClienteHistorialDto>> ObtenerHistorialAsync(
        int clienteId,
        CancellationToken ct = default
    )
    {
        var clienteEntity = await db
            .Clientes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == clienteId, ct);
        if (clienteEntity is null)
            return ServiceResult<ClienteHistorialDto>.Failure("Cliente no encontrado.");
        var cliente = Map(clienteEntity, await SaldoAsync(clienteId, ct));

        var ventasEntities = await db
            .Ventas.AsNoTracking()
            .Include(x => x.Pedido)
                .ThenInclude(x => x.Cliente)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.Producto)
            .Include(x => x.Detalles)
                .ThenInclude(x => x.UnidadInventario)
                    .ThenInclude(x => x!.Producto)
            .Where(x => x.Pedido.ClienteId == clienteId)
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Id)
            .ToListAsync(ct);
        var ventas = ventasEntities.Select(MapVenta).ToList();

        var pagos = await db
            .Pagos.AsNoTracking()
            .Where(x => x.ClienteId == clienteId)
            .OrderByDescending(x => x.Fecha)
            .ThenByDescending(x => x.Id)
            .Select(x => new PagoDto(
                x.Id,
                x.ClienteId,
                x.Cliente.Nombres + (x.Cliente.Apellidos == null ? "" : " " + x.Cliente.Apellidos),
                x.Fecha,
                x.Monto,
                x.MetodoPago,
                x.Referencia,
                x.Observaciones
            ))
            .ToListAsync(ct);

        return ServiceResult<ClienteHistorialDto>.Ok(
            new ClienteHistorialDto(cliente, ventas, pagos)
        );
    }

    internal static VentaDto MapVenta(Venta x) =>
        new(
            x.Id,
            x.CodigoInterno,
            x.Fecha,
            x.Estado,
            x.Observaciones,
            x.PedidoId,
            x.Pedido.ClienteId,
            x.Pedido.ClienteId == null ? ((x.NombreOcasional + " " + x.ApellidoOcasional).Trim().Length == 0 ? "Consumidor Final (CF)" : (x.NombreOcasional + " " + x.ApellidoOcasional).Trim()) : x.Pedido.Cliente.Nombres
                + (x.Pedido.Cliente.Apellidos == null ? "" : " " + x.Pedido.Cliente.Apellidos),
            x.Detalles.Sum(d => d.PrecioFinal),
            x.Detalles.Select(d => new DetalleVentaDto(
                    d.Id,
                    d.UnidadInventarioId,
                    d.UnidadInventario?.CodigoInterno,
                    d.ProductoId ?? d.UnidadInventario!.ProductoId,
                    d.Producto?.Nombre ?? d.UnidadInventario!.Producto.Nombre,
                    d.CostoUnitario ?? 0m,
                    d.PrecioFinal,
                    d.Observaciones,
                    d.CostoConocido && d.CostoUnitario.HasValue
                ))
                .ToList(),
            x.Pedido.ClienteId == null
        );

    private async Task<IReadOnlyList<ClienteDto>> MapConSaldosAsync(
        IReadOnlyCollection<Cliente> clientes,
        CancellationToken ct
    )
    {
        if (clientes.Count == 0)
            return [];

        var saldos = await SaldoConsultas.PorClientesAsync(db, clientes.Select(x => x.Id).ToArray(), ct);
        return clientes.Select(x => Map(x, saldos.GetValueOrDefault(x.Id))).ToList();
    }

    private async Task<decimal> SaldoAsync(int id, CancellationToken ct)
        => await SaldoConsultas.CalcularAsync(db, id, ct);

    private static ClienteDto Map(Cliente x, decimal saldo) =>
        new(x.Id, x.Nombres, x.Apellidos, x.Telefono, x.Direccion, x.Observaciones, saldo);
}

public sealed class CategoriaService(ResellManagerDbContext db) : ICategoriaService
{
    public async Task<ServiceResult<CategoriaDto>> CrearAsync(
        CategoriaInput input, CancellationToken ct = default)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var error = await ValidarAsync(input, null, ct);
        if (error is not null) return ServiceResult<CategoriaDto>.Failure(error);
        var categoria = new Categoria
        {
            Nombre = input.Nombre.Trim(),
            Observaciones = input.Observaciones?.Trim(),
            CategoriaPadreId = input.CategoriaPadreId, TipoProducto=input.TipoProducto??ResellManager.Domain.Enums.TipoProductoCategoria.General
        };
        db.Categorias.Add(categoria);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return await ObtenerPorIdAsync(categoria.Id, ct);
    }

    public async Task<ServiceResult<CategoriaDto>> EditarAsync(
        int id, CategoriaInput input, CancellationToken ct = default)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var categoria = await db.Categorias.FindAsync([id], ct);
        if (categoria is null) return ServiceResult<CategoriaDto>.Failure("Categoría no encontrada.");
        var error = await ValidarAsync(input, id, ct);
        if (error is not null) return ServiceResult<CategoriaDto>.Failure(error);
        categoria.Nombre = input.Nombre.Trim();
        categoria.Observaciones = input.Observaciones?.Trim();
        categoria.CategoriaPadreId = input.CategoriaPadreId;
        if(input.TipoProducto is {} tipo)categoria.TipoProducto=tipo;
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return await ObtenerPorIdAsync(id, ct);
    }

    public async Task<ServiceResult<CategoriaDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        var categoria = await Query(db.Categorias.Where(x => x.Id == id)).FirstOrDefaultAsync(ct);
        return categoria is null
            ? ServiceResult<CategoriaDto>.Failure("Categoría no encontrada.")
            : ServiceResult<CategoriaDto>.Ok(categoria);
    }

    public async Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken ct = default) =>
        await Query(db.Categorias.OrderBy(x => x.CategoriaPadre == null ? x.Nombre : x.CategoriaPadre.Nombre)
            .ThenBy(x => x.CategoriaPadreId.HasValue).ThenBy(x => x.Nombre).ThenBy(x => x.Id))
            .ToListAsync(ct);

    private async Task<string?> ValidarAsync(CategoriaInput input, int? id, CancellationToken ct)
    {
        if (input.TipoProducto is {} tipo && !Enum.IsDefined(tipo)) return "Tipo de categoría inválido.";
        if (string.IsNullOrWhiteSpace(input.Nombre)) return "El nombre es obligatorio.";
        if (!input.CategoriaPadreId.HasValue) return null;
        if (input.CategoriaPadreId == id) return "Una categoría no puede ser su propia categoría padre.";
        var padre = await db.Categorias.AsNoTracking()
            .Where(x => x.Id == input.CategoriaPadreId.Value)
            .Select(x => new { x.CategoriaPadreId }).FirstOrDefaultAsync(ct);
        if (padre is null) return "Categoría padre no encontrada.";
        if (padre.CategoriaPadreId.HasValue) return "La categoría padre debe ser una raíz; solo se permiten dos niveles.";
        if (id.HasValue && await db.Categorias.AnyAsync(x => x.CategoriaPadreId == id.Value, ct))
            return "Una categoría con subcategorías no puede convertirse en hija.";
        return null;
    }

    private static IQueryable<CategoriaDto> Query(IQueryable<Categoria> categorias) => categorias.AsNoTracking()
        .Select(x => new CategoriaDto(x.Id, x.Nombre, x.Observaciones, x.CategoriaPadreId,
            x.CategoriaPadre == null ? null : x.CategoriaPadre.Nombre, x.Subcategorias.Any()) {TipoProducto=x.TipoProducto});
}

public sealed class ProductoService(ResellManagerDbContext db, ICuentaOperativa? acceso = null) : IProductoService, IConsultaProductoCodigoBarras
{
    public Task<ProductoPaginaDto> ListarPaginaAsync(string? termino = null, int? categoriaId = null,
        ProductoCursorDto? cursor = null, int tamano = 20, CancellationToken ct = default) => ListarCoreAsync(null, termino, categoriaId, cursor, tamano, ct);

    public Task<ProductoPaginaDto> ListarFiltradosAsync(ProductoFiltros filtros, string? termino = null, int? categoriaId = null,
        ProductoCursorDto? cursor = null, CancellationToken ct = default) => ListarCoreAsync(filtros, termino, categoriaId, cursor, 20, ct);

    private async Task<ProductoPaginaDto> ListarCoreAsync(ProductoFiltros? filtros, string? termino, int? categoriaId,
        ProductoCursorDto? cursor, int tamano, CancellationToken ct)
    {
        if (tamano is < 1 or > 20) throw new ArgumentOutOfRangeException(nameof(tamano));
        if (cursor is { Id: <= 0 } || cursor is { Nombre: null }) throw new ArgumentException("Cursor inválido.", nameof(cursor));
        var texto = (termino ?? string.Empty).Trim().ToLowerInvariant();
        var contexto = filtros is null || filtros == new ProductoFiltros() ? null : FinanzasService.Huella(filtros);
        if (cursor is not null && cursor.Contexto != contexto) throw new ArgumentException("El cursor no pertenece a estos filtros.");
        var consulta=ConsultaFiltrada(filtros,termino,categoriaId);
        var filas = consulta.Select(x => new { Producto = x, Exacta = texto.Length > 0
            && (x.CodigoInterno.ToLower() == texto || db.CodigosAnterioresProducto.Any(a => a.ProductoId == x.Id && a.CodigoAnterior.ToLower() == texto) || (x.CodigoBarras != null && x.CodigoBarras.ToLower() == texto)) });
        if (cursor is not null)
            filas = filas.Where(x => (cursor.CoincidenciaExacta && !x.Exacta)
                || (x.Exacta == cursor.CoincidenciaExacta
                    && (string.Compare(x.Producto.Nombre, cursor.Nombre) > 0
                        || (x.Producto.Nombre == cursor.Nombre && x.Producto.Id > cursor.Id))));
        var pagina = await filas.OrderByDescending(x => x.Exacta).ThenBy(x => x.Producto.Nombre).ThenBy(x => x.Producto.Id)
            .Take(tamano + 1)
            .Select(x => new
            {
                Producto = new ProductoDto(x.Producto.Id, x.Producto.CodigoInterno, x.Producto.CodigoBarras,
                    x.Producto.Nombre, x.Producto.Descripcion, x.Producto.Marca, x.Producto.Modelo, x.Producto.Color,
                    x.Producto.Talla, x.Producto.PrecioSugerido, x.Producto.CategoriaId, x.Producto.Categoria.Nombre,
                    x.Producto.ContenidoMl, x.Producto.PesoGramos, x.Producto.Presentacion, x.Producto.ImagenPrincipalRuta) { GrupoId = db.VinculosVariantes.Where(v=>v.ProductoId==x.Producto.Id).Select(v=>(Guid?)v.GrupoId).FirstOrDefault(), EsCalzado = x.Producto.Categoria.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado || x.Producto.Categoria.CategoriaPadre!=null&&x.Producto.Categoria.CategoriaPadre.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado, TipoTalla = x.Producto.TipoTalla, TallaHombre = x.Producto.TallaHombre, TallaMujer = x.Producto.TallaMujer, Archivado = x.Producto.Archivado, Version = x.Producto.Version },
                x.Exacta
            }).ToListAsync(ct);
        var hayMas = pagina.Count > tamano;
        if (hayMas) pagina.RemoveAt(tamano);
        var siguiente = hayMas ? new ProductoCursorDto(pagina[^1].Producto.Nombre, pagina[^1].Producto.Id, pagina[^1].Exacta, contexto) : null;
        return new(pagina.Select(x => x.Producto).ToList(), hayMas, siguiente);
    }

    internal IQueryable<Producto> ConsultaFiltrada(ProductoFiltros? filtros,string? termino,int? categoriaId)
    {
        var texto=(termino??string.Empty).Trim().ToLowerInvariant();
        IQueryable<Producto> consulta = db.Productos.AsNoTracking().Where(x => x.Archivado == (filtros != null && filtros.Archivados));
        if (filtros is { } f)
        {
            if (f.MlDesde < 0 || f.MlHasta < 0 || f.GramosDesde < 0 || f.GramosHasta < 0 || f.MlDesde > f.MlHasta || f.GramosDesde > f.GramosHasta)
                throw new ArgumentException("Rangos inválidos.");
            if(f.SinPrecio) consulta=consulta.Where(x=>x.PrecioSugerido==0);
            if(!string.IsNullOrWhiteSpace(f.Marca)) consulta=consulta.Where(x=>x.Marca!=null&&x.Marca.ToLower().Contains(f.Marca.Trim().ToLower()));
            if(!string.IsNullOrWhiteSpace(f.Modelo)) consulta=consulta.Where(x=>x.Modelo!=null&&x.Modelo.ToLower().Contains(f.Modelo.Trim().ToLower()));
            if(!string.IsNullOrWhiteSpace(f.Color)) consulta=consulta.Where(x=>x.Color!=null&&x.Color.ToLower().Contains(f.Color.Trim().ToLower()));
            if(!string.IsNullOrWhiteSpace(f.Talla))
            {
                var talla = f.Talla.Trim().ToLowerInvariant();
                decimal? numero = TallasCalzado.Intentar(talla, out var n) ? n : null;
                consulta=consulta.Where(x=>x.Talla!=null&&x.Talla.ToLower()==talla || numero!=null&&(x.TallaHombre==numero||x.TallaMujer==numero));
            }
            if(!string.IsNullOrWhiteSpace(f.Presentacion)) consulta=consulta.Where(x=>x.Presentacion!=null&&x.Presentacion.ToLower().Contains(f.Presentacion.Trim().ToLower()));
            if(f.MlDesde.HasValue)consulta=consulta.Where(x=>x.ContenidoMl>=f.MlDesde);
            if(f.MlHasta.HasValue)consulta=consulta.Where(x=>x.ContenidoMl<=f.MlHasta);
            if(f.GramosDesde.HasValue)consulta=consulta.Where(x=>x.PesoGramos>=f.GramosDesde);
            if(f.GramosHasta.HasValue)consulta=consulta.Where(x=>x.PesoGramos<=f.GramosHasta);
        }
        decimal? tallaBuscada = TallasCalzado.Intentar(texto, out var nTalla) ? nTalla : null;
        if (texto.Length > 0)
            consulta = consulta.Where(x => x.Nombre.ToLower().Contains(texto)
                || (x.Marca != null && x.Marca.ToLower().Contains(texto)) || (x.Modelo != null && x.Modelo.ToLower().Contains(texto))
                || (x.Talla != null && x.Talla.ToLower() == texto) || (tallaBuscada != null && (x.TallaHombre == tallaBuscada || x.TallaMujer == tallaBuscada))
                || x.CodigoInterno.ToLower().Contains(texto)
                || db.CodigosAnterioresProducto.Any(a => a.ProductoId == x.Id && a.CodigoAnterior.ToLower().Contains(texto))
                || (x.CodigoBarras != null && x.CodigoBarras.ToLower().Contains(texto)));
        if (categoriaId.HasValue) consulta = consulta.Where(x => x.CategoriaId == categoriaId.Value);
        if(filtros?.ConGrupo is {} conGrupo)consulta=consulta.Where(p=>db.VinculosVariantes.Any(v=>v.ProductoId==p.Id)==conGrupo);
        return consulta;
    }

    public async Task<ServiceResult<ProductoDto>> CrearAsync(
        ProductoInput input,
        CancellationToken ct = default
    )
    {
        await using var transaccion = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        var asignado = await CodigosProducto.ReservarAsync(db, ct);
        var x = new Producto { Id = asignado.Id, CodigoInterno = asignado.Codigo };
        input=await CategoriaValidadaAsync(input,ct);
        var error = await Validar(input, x.CodigoInterno, null, ct);
        if (error is not null)
            return ServiceResult<ProductoDto>.Failure(error);
        Apply(x, input);
        db.Productos.Add(x);
        await db.SaveChangesAsync(ct);
        if (transaccion is not null) await transaccion.CommitAsync(ct);
        return await ObtenerPorIdAsync(x.Id, ct);
    }

    public async Task<ServiceResult<ProductoDto>> EditarAsync(
        int id,
        ProductoInput input,
        CancellationToken ct = default
    )
    {
        await using var transaccion = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        var x = await db.Productos.FindAsync([id], ct);
        if (x is null)
            return ServiceResult<ProductoDto>.Failure("Producto no encontrado.");
        await db.Entry(x).ReloadAsync(ct);
        if (x.Archivado) return ServiceResult<ProductoDto>.Failure("El producto está archivado. Restáuralo antes de editar.");
        if (input.VersionEsperada.HasValue && input.VersionEsperada != x.Version)
            return ServiceResult<ProductoDto>.Failure("El producto cambió. Recarga antes de guardar.");
        input=await CategoriaValidadaAsync(input,ct);
        var error = await Validar(input, x.CodigoInterno, id, ct);
        if (error is not null)
            return ServiceResult<ProductoDto>.Failure(error);
        CuentaOperativa? actor = null;
        if (x.PrecioSugerido != input.PrecioSugerido && acceso is not null)
        {
            actor = await acceso.ObtenerAsync(ct);
            if (actor is null) return ServiceResult<ProductoDto>.Failure("Acceso requerido.");
        }
        var mismaIdentidad=x.Color==input.Color&&x.Talla==input.Talla&&x.TipoTalla==input.TipoTalla&&x.Presentacion==input.Presentacion&&x.ContenidoMl==input.ContenidoMl&&x.PesoGramos==input.PesoGramos
            &&x.TallaHombre==(TallasCalzado.Intentar(input.TallaHombre,out var m)?m:null)&&x.TallaMujer==(TallasCalzado.Intentar(input.TallaMujer,out var w)?w:null);
        var errorVariante = mismaIdentidad ? null : await ProductoOperacionesService.ActualizarFirmaAsync(db, id, input, ct);
        if (errorVariante is not null) return ServiceResult<ProductoDto>.Failure(errorVariante);
        if (x.PrecioSugerido != input.PrecioSugerido)
        {
            db.CambiosPrecioProducto.Add(new() { Id = Guid.NewGuid(), ProductoId = id,
                Anterior = x.PrecioSugerido, Nuevo = input.PrecioSugerido,
                UsuarioId = actor?.UsuarioId ?? "sistema", RegistradoUtc = DateTime.UtcNow });
        }
        Apply(x, input);
        try
        {
            await db.SaveChangesAsync(ct);
            if (transaccion is not null) await transaccion.CommitAsync(ct);
            return await ObtenerPorIdAsync(id, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return ServiceResult<ProductoDto>.Failure("El producto cambió. Recarga antes de guardar.");
        }
        catch
        {
            // No deja precio, firma ni auditoría pendientes para otro guardado del mismo circuito.
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<ServiceResult<ProductoDto>> ObtenerPorIdAsync(
        int id,
        CancellationToken ct = default
    )
    {
        var x = await Query(db.Productos.Where(x => x.Id == id)).FirstOrDefaultAsync(ct);
        return x is null
            ? ServiceResult<ProductoDto>.Failure("Producto no encontrado.")
            : ServiceResult<ProductoDto>.Ok(x);
    }

    public async Task<IReadOnlyList<ProductoDto>> ListarAsync(CancellationToken ct = default) =>
        await Query(db.Productos.Where(x => !x.Archivado).OrderBy(x => x.Nombre)).ToListAsync(ct);

    public async Task<IReadOnlyList<ProductoDto>> BuscarAsync(
        string termino,
        CancellationToken ct = default,
        int? limite = null,
        int? categoriaId = null
    )
    {
        termino = termino.Trim();
        var terminoMinusculas = termino.ToLowerInvariant();
        decimal? tallaBuscada = TallasCalzado.Intentar(termino, out var nTalla) ? nTalla : null;
        var productos = db.Productos.Where(x => !x.Archivado).Where(x =>
            x.Nombre.ToLower().Contains(terminoMinusculas)
            || (x.Marca != null && x.Marca.ToLower().Contains(terminoMinusculas)) || (x.Modelo != null && x.Modelo.ToLower().Contains(terminoMinusculas))
            || (x.Talla != null && x.Talla.ToLower() == terminoMinusculas) || (tallaBuscada != null && (x.TallaHombre == tallaBuscada || x.TallaMujer == tallaBuscada))
            || x.CodigoInterno.ToLower().Contains(terminoMinusculas)
                || db.CodigosAnterioresProducto.Any(a => a.ProductoId == x.Id && a.CodigoAnterior.ToLower().Contains(terminoMinusculas))
            || (x.CodigoBarras != null && x.CodigoBarras.ToLower().Contains(terminoMinusculas))
        );
        if (categoriaId.HasValue) productos = productos.Where(x => x.CategoriaId == categoriaId.Value);
        IQueryable<Producto> ordenados = productos
            .OrderByDescending(x => x.CodigoInterno.ToLower() == terminoMinusculas || db.CodigosAnterioresProducto.Any(a => a.ProductoId == x.Id && a.CodigoAnterior.ToLower() == terminoMinusculas)
                || (x.CodigoBarras != null && x.CodigoBarras.ToLower() == terminoMinusculas))
            .ThenBy(x => x.Nombre).ThenBy(x => x.Id);
        if (limite.HasValue)
            ordenados = ordenados.Take(Math.Clamp(limite.Value, 1, 50));
        return await Query(ordenados).ToListAsync(ct);
    }

    public async Task<ProductoDto?> ObtenerPorCodigoBarrasAsync(string codigo, CancellationToken ct = default)
    {
        var coincidencias = await Query(db.Productos.Where(x => !x.Archivado).Where(x => x.CodigoBarras == codigo || x.CodigoInterno == codigo || db.CodigosAnterioresProducto.Any(a => a.ProductoId == x.Id && a.CodigoAnterior == codigo)).OrderBy(x=>x.Id)).Take(2).ToListAsync(ct);
        if(coincidencias.Count>1) throw new InvalidOperationException("Código ambiguo: coincide con más de un producto. Resuelve la colisión antes de continuar.");
        return coincidencias.SingleOrDefault();
    }

    private async Task<ProductoInput> CategoriaValidadaAsync(ProductoInput input,CancellationToken ct)
    {
        var calzado=await db.Categorias.AsNoTracking().Where(c=>c.Id==input.CategoriaId)
            .Select(c=>c.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado || c.CategoriaPadre!=null&&c.CategoriaPadre.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado).FirstOrDefaultAsync(ct);
        return input with {EsCalzado=calzado};
    }
    private async Task<string?> Validar(ProductoInput x, string codigoInterno, int? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(x.Nombre))
            return "El nombre es obligatorio.";
        var anterior = id.HasValue ? (await ObtenerPorIdAsync(id.Value,ct)).Value : null;
        if (ValidacionProducto.Errores(x,anterior).FirstOrDefault() is {} errorProducto) return errorProducto;
        if (x.PrecioSugerido < 0 || !FinanzasService.Moneda(x.PrecioSugerido))
            return "El precio sugerido debe ser Q0 o mayor, con hasta dos decimales.";
        if (await CodigosProducto.BarcodeOcupaIdentificadorAsync(db, x.CodigoBarras, id, ct))
            return "El código de barras coincide con un código interno o alias de otro producto.";
        if (x.ContenidoMl is <= 0)
            return "El contenido en ml debe ser mayor que cero.";
        if (x.PesoGramos is <= 0)
            return "El peso en gramos debe ser mayor que cero.";
        if (x.ContenidoMl.HasValue && x.PesoGramos.HasValue)
            return "Un producto no puede tener contenido en ml y peso en gramos simultáneamente.";
        if (x.Presentacion is { Length: > 100 })
            return "La presentación no puede superar los 100 caracteres.";
        var categoria = await db.Categorias.AsNoTracking().Where(c => c.Id == x.CategoriaId)
            .Select(c => new { c.Id, c.CategoriaPadreId,
                PadreDePadreId = c.CategoriaPadre == null ? (int?)null : c.CategoriaPadre.CategoriaPadreId })
            .SingleOrDefaultAsync(ct);
        if (categoria is null) return "Categoría no encontrada.";
        if (categoria.CategoriaPadreId == categoria.Id || categoria.PadreDePadreId.HasValue)
            return "La categoría del producto debe ser una raíz o una subcategoría de una raíz.";
        if (x.CategoriaPrincipalId.HasValue)
        {
            var principal = await db.Categorias.AsNoTracking()
                .Where(c => c.Id == x.CategoriaPrincipalId.Value)
                .Select(c => new { c.Id, c.CategoriaPadreId }).SingleOrDefaultAsync(ct);
            if (principal is null || principal.CategoriaPadreId.HasValue)
                return "Selecciona una categoría principal válida.";
            if (categoria.Id != principal.Id && categoria.CategoriaPadreId != principal.Id)
                return "La subcategoría no pertenece a la categoría principal seleccionada.";
        }
        if (
            await db.Productos.AnyAsync(
                p => p.CodigoInterno == codigoInterno && p.Id != id,
                ct
            )
        )
            return "El código interno ya está registrado.";
        return null;
    }

    private static void Apply(Producto x, ProductoInput i)
    {
        x.CodigoBarras = i.CodigoBarras;
        if(x.Nombre != i.Nombre) x.Nombre = i.Nombre.Trim();
        if(x.Descripcion != i.Descripcion) x.Descripcion = i.Descripcion?.Trim();
        if(x.Marca != i.Marca) x.Marca = i.Marca?.Trim();
        if(x.Modelo != i.Modelo) x.Modelo = i.Modelo?.Trim();
        if(x.Color != i.Color) x.Color = i.Color?.Trim();
        if(x.Talla != i.Talla) x.Talla = i.EsCalzado ? TallasCalzado.Normalizar(i.Talla) : i.Talla?.Trim();
        x.EsCalzado = i.EsCalzado;
        x.TipoTalla = i.TipoTalla;
        x.TallaHombre = TallasCalzado.Intentar(i.TallaHombre, out var hombre) ? hombre : null;
        x.TallaMujer = TallasCalzado.Intentar(i.TallaMujer, out var mujer) ? mujer : null;
        x.ContenidoMl = i.ContenidoMl;
        x.PesoGramos = i.PesoGramos;
        x.Presentacion = i.Presentacion?.Trim();
        x.PrecioSugerido = i.PrecioSugerido;
        x.CategoriaId = i.CategoriaId;
    }

    private IQueryable<ProductoDto> Query(IQueryable<Producto>? productos = null) =>
        (productos ?? db.Productos)
            .AsNoTracking()
            .Select(x => new ProductoDto(
                x.Id,
                x.CodigoInterno,
                x.CodigoBarras,
                x.Nombre,
                x.Descripcion,
                x.Marca,
                x.Modelo,
                x.Color,
                x.Talla,
                x.PrecioSugerido,
                x.CategoriaId,
                x.Categoria.Nombre,
                x.ContenidoMl,
                x.PesoGramos,
                x.Presentacion,
                x.ImagenPrincipalRuta
            ) { GrupoId = db.VinculosVariantes.Where(v=>v.ProductoId==x.Id).Select(v=>(Guid?)v.GrupoId).FirstOrDefault(), EsCalzado = x.Categoria.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado || x.Categoria.CategoriaPadre!=null&&x.Categoria.CategoriaPadre.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado, TipoTalla = x.TipoTalla, TallaHombre = x.TallaHombre, TallaMujer = x.TallaMujer, Archivado = x.Archivado, Version = x.Version });
}

public sealed class ProveedorService(ResellManagerDbContext db) : IProveedorService
{
    public async Task<IReadOnlyList<ProveedorDto>> BuscarAsync(string termino, CancellationToken ct = default, int? limite = 12)
    {
        var texto = termino.Trim().ToLowerInvariant();
        IQueryable<Proveedor> proveedores = db.Proveedores.AsNoTracking()
            .Where(x => x.Nombre.ToLower().Contains(texto)
                || (x.Telefono != null && x.Telefono.Contains(texto)))
            .OrderByDescending(x => x.Telefono == texto)
            .ThenBy(x => x.Nombre).ThenBy(x => x.Id);
        if (limite.HasValue) proveedores = proveedores.Take(Math.Clamp(limite.Value, 1, 50));
        return await proveedores.Select(x => Map(x)).ToListAsync(ct);
    }

    public async Task<ServiceResult<ProveedorDto>> CrearAsync(
        ProveedorInput input,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(input.Nombre))
            return ServiceResult<ProveedorDto>.Failure("El nombre es obligatorio.");
        var x = new Proveedor();
        Apply(x, input);
        db.Proveedores.Add(x);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProveedorDto>.Ok(Map(x));
    }

    public async Task<ServiceResult<ProveedorDto>> EditarAsync(
        int id,
        ProveedorInput input,
        CancellationToken ct = default
    )
    {
        var x = await db.Proveedores.FindAsync([id], ct);
        if (x is null)
            return ServiceResult<ProveedorDto>.Failure("Proveedor no encontrado.");
        if (string.IsNullOrWhiteSpace(input.Nombre))
            return ServiceResult<ProveedorDto>.Failure("El nombre es obligatorio.");
        Apply(x, input);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ProveedorDto>.Ok(Map(x));
    }

    public async Task<ServiceResult<ProveedorDto>> ObtenerPorIdAsync(
        int id,
        CancellationToken ct = default
    )
    {
        var x = await db.Proveedores.AsNoTracking().FirstOrDefaultAsync(y => y.Id == id, ct);
        return x is null
            ? ServiceResult<ProveedorDto>.Failure("Proveedor no encontrado.")
            : ServiceResult<ProveedorDto>.Ok(Map(x));
    }

    public async Task<IReadOnlyList<ProveedorDto>> ListarAsync(CancellationToken ct = default) =>
        await db
            .Proveedores.AsNoTracking()
            .OrderBy(x => x.Nombre)
            .Select(x => Map(x))
            .ToListAsync(ct);

    private static void Apply(Proveedor x, ProveedorInput i)
    {
        if(x.Nombre != i.Nombre) x.Nombre = i.Nombre.Trim();
        x.Telefono = i.Telefono?.Trim();
        x.CodigoPais = i.CodigoPais?.Trim();
        if(x.Descripcion != i.Descripcion) x.Descripcion = i.Descripcion?.Trim();
    }

    private static ProveedorDto Map(Proveedor x) =>
        new(x.Id, x.Nombre, x.Telefono, x.CodigoPais, x.Descripcion);
}
