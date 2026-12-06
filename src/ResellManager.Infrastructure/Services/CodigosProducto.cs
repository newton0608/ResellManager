using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ResellManager.Application.Common;
using ResellManager.Infrastructure.Persistence;

namespace ResellManager.Infrastructure.Services;

internal static class CodigosProducto
{
    // Todas las altas comparten una transacción SQLite de escritura, también cuando la galería la inicia.
    // Se respeta sqlite_sequence para no reutilizar IDs borrados. No hay un contador comercial adicional.
    internal static async Task<(int Id, string Codigo)> ReservarAsync(ResellManagerDbContext db, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("La asignación del código requiere una transacción.");
        using var comando = db.Database.GetDbConnection().CreateCommand();
        comando.Transaction = db.Database.CurrentTransaction.GetDbTransaction();
        comando.CommandText = "SELECT MAX(COALESCE((SELECT seq FROM sqlite_sequence WHERE name='Productos'),0), COALESCE((SELECT MAX(Id) FROM Productos),0)) + 1";
        var siguiente = Convert.ToInt64(await comando.ExecuteScalarAsync(ct));
        if (siguiente > int.MaxValue) throw new InvalidOperationException("Se agotó el rango de identificadores de Producto.");
        var codigo = CodigosInternos.CrearCodigoProducto(siguiente);
        if (!await ExisteAsync(db, codigo, ct)) return ((int)siguiente, codigo);

        // La excepción evita apropiarse de un código antiguo o de fabricante de otro producto.
        comando.CommandText = """
            SELECT MAX(Valor) FROM (
                SELECT COALESCE(MAX(Id),0) AS Valor FROM Productos
                UNION ALL
                SELECT MAX(CAST(substr(Codigo,5) AS INTEGER)) FROM (
                    SELECT CodigoInterno AS Codigo FROM Productos
                    UNION ALL SELECT CodigoBarras FROM Productos WHERE CodigoBarras IS NOT NULL
                    UNION ALL SELECT CodigoAnterior FROM CodigosAnterioresProducto
                    UNION ALL SELECT Codigo FROM CodigosProductosRetirados
                ) WHERE substr(Codigo,1,4)='PRO-' AND length(substr(Codigo,5)) BETWEEN 1 AND 18
                    AND substr(Codigo,5) NOT GLOB '*[^0-9]*'
            )
            """;
        var numero = Math.Max(siguiente, Convert.ToInt64(await comando.ExecuteScalarAsync(ct))) + 1;
        codigo = CodigosInternos.CrearCodigoProducto(numero);
        if (await ExisteAsync(db, codigo, ct)) throw new InvalidOperationException("No fue posible reservar un código libre.");
        return ((int)siguiente, codigo);
    }

    internal static async Task<bool> ExisteAsync(ResellManagerDbContext db, string codigo, CancellationToken ct) =>
        await db.Productos.AnyAsync(x => x.CodigoInterno == codigo || x.CodigoBarras == codigo, ct)
        || await db.CodigosAnterioresProducto.AnyAsync(x => x.CodigoAnterior == codigo, ct)
        || await db.CodigosProductosRetirados.AnyAsync(x => x.Codigo == codigo, ct);

    internal static async Task<bool> BarcodeOcupaIdentificadorAsync(ResellManagerDbContext db, string? codigo, int? propio, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(codigo)) return false;
        return await db.Productos.AnyAsync(x => x.Id != propio && x.CodigoInterno == codigo, ct)
            || await db.CodigosAnterioresProducto.AnyAsync(x => x.ProductoId != propio && x.CodigoAnterior == codigo, ct)
            || await db.CodigosProductosRetirados.AnyAsync(x => x.Codigo == codigo, ct);
    }
}
