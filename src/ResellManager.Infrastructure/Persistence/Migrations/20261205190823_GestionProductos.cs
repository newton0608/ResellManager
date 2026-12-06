using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ResellManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GestionProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Archivado",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "CodigosProductosRetirados",
                columns: table => new
                {
                    Codigo = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: false),
                    UsuarioId = table.Column<string>(type: "TEXT", nullable: false),
                    RegistradoUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigosProductosRetirados", x => x.Codigo);
                });
            // Defensa adicional para caminos directos; no filtra lecturas históricas ni anulaciones.
            foreach (var tabla in new[] { "DetallesCompra", "DetallesPedido", "DetallesVenta", "UnidadesInventario", "VinculosVariantes" })
                migrationBuilder.Sql($"""
                    CREATE TRIGGER "TR_{tabla}_ProductoActivo" BEFORE INSERT ON "{tabla}"
                    WHEN EXISTS(SELECT 1 FROM Productos WHERE Id=NEW.ProductoId AND Archivado=1)
                    BEGIN SELECT RAISE(ABORT, 'Producto archivado: restaure antes de operar'); END;
                    """);
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_Reserva_ProductoActivo BEFORE UPDATE OF DetallePedidoReservaId ON UnidadesInventario
                WHEN NEW.DetallePedidoReservaId IS NOT NULL AND NEW.DetallePedidoReservaId IS NOT OLD.DetallePedidoReservaId
                  AND EXISTS(SELECT 1 FROM Productos WHERE Id=NEW.ProductoId AND Archivado=1)
                BEGIN SELECT RAISE(ABORT, 'Producto archivado: no admite nuevas reservas'); END;
                CREATE TRIGGER TR_Productos_CodigoRetirado BEFORE INSERT ON Productos
                WHEN EXISTS(SELECT 1 FROM CodigosProductosRetirados WHERE Codigo=NEW.CodigoInterno OR Codigo=NEW.CodigoBarras)
                BEGIN SELECT RAISE(ABORT, 'Identificador retirado: no puede reutilizarse'); END;
                CREATE TRIGGER TR_Productos_BarrasRetirado BEFORE UPDATE OF CodigoBarras ON Productos
                WHEN EXISTS(SELECT 1 FROM CodigosProductosRetirados WHERE Codigo=NEW.CodigoBarras)
                BEGIN SELECT RAISE(ABORT, 'Identificador retirado: no puede reutilizarse'); END;
                CREATE TRIGGER TR_CodigosRetirados_Inmutables_Update BEFORE UPDATE ON CodigosProductosRetirados
                BEGIN SELECT RAISE(ABORT, 'Identificador retirado inmutable'); END;
                CREATE TRIGGER TR_CodigosRetirados_Inmutables_Delete BEFORE DELETE ON CodigosProductosRetirados
                BEGIN SELECT RAISE(ABORT, 'Identificador retirado inmutable'); END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Restaurar el respaldo previo junto con la aplicación compatible; no eliminar estados ni identificadores emitidos.");
        }
    }
}
