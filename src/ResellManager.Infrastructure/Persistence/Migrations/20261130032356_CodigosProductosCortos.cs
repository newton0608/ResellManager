using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ResellManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CodigosProductosCortos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CodigosAnterioresProducto",
                columns: table => new
                {
                    CodigoAnterior = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: false),
                    CodigoNuevo = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Migracion = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    RegistradoUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigosAnterioresProducto", x => x.CodigoAnterior);
                    table.ForeignKey(
                        name: "FK_CodigosAnterioresProducto_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CodigosAnterioresProducto_ProductoId",
                table: "CodigosAnterioresProducto",
                column: "ProductoId");

            migrationBuilder.Sql("""
                -- EF ejecuta todo el cambio y su registro en __EFMigrationsHistory en una transacción.
                -- El conjunto completo se resuelve antes de actualizar un solo código de Producto.
                CREATE TEMP TABLE __CodigosProductoNuevos (
                    ProductoId INTEGER NOT NULL PRIMARY KEY,
                    CodigoAnterior TEXT NOT NULL UNIQUE,
                    CodigoNuevo TEXT NOT NULL UNIQUE
                );
                WITH Nombres AS (
                    SELECT Id AS ProductoId, CodigoInterno AS Codigo FROM Productos
                    UNION ALL SELECT Id, CodigoBarras FROM Productos WHERE CodigoBarras IS NOT NULL
                ), Preferidos AS (
                    SELECT p.Id, p.CodigoInterno,
                        'PRO-' || printf('%06d',p.Id) AS Preferido,
                        CASE WHEN p.Id<=0 OR EXISTS (
                            SELECT 1 FROM Nombres n WHERE n.ProductoId<>p.Id AND n.Codigo='PRO-' || printf('%06d',p.Id)
                        ) THEN 1 ELSE 0 END AS Ocupado
                    FROM Productos p
                ), Limite AS (
                    SELECT MAX(Valor) AS Numero FROM (
                        SELECT COALESCE(MAX(Id),0) AS Valor FROM Productos
                        UNION ALL SELECT COALESCE(MAX(CAST(substr(Codigo,5) AS INTEGER)),0) FROM Nombres
                            WHERE substr(Codigo,1,4)='PRO-' AND length(substr(Codigo,5)) BETWEEN 1 AND 18
                                AND substr(Codigo,5) NOT GLOB '*[^0-9]*'
                    )
                ), Alternativos AS (
                    SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS Posicion FROM Preferidos WHERE Ocupado=1
                )
                INSERT INTO __CodigosProductoNuevos(ProductoId,CodigoAnterior,CodigoNuevo)
                SELECT p.Id,p.CodigoInterno,
                    CASE WHEN p.Ocupado=0 THEN p.Preferido ELSE 'PRO-' || printf('%06d',l.Numero+a.Posicion) END
                FROM Preferidos p CROSS JOIN Limite l LEFT JOIN Alternativos a ON a.Id=p.Id;

                INSERT INTO CodigosAnterioresProducto(CodigoAnterior,ProductoId,CodigoNuevo,Migracion,RegistradoUtc)
                SELECT CodigoAnterior,ProductoId,CodigoNuevo,'CodigosProductosCortos-v1',strftime('%Y-%m-%d %H:%M:%f','now')
                FROM __CodigosProductoNuevos;

                UPDATE Productos SET CodigoInterno=(SELECT CodigoNuevo FROM __CodigosProductoNuevos m WHERE m.ProductoId=Productos.Id);

                CREATE TEMP TABLE __ValidarCodigosProducto (
                    Valido INTEGER CONSTRAINT CK_MigracionCodigosProductos_Verificacion CHECK (Valido=1)
                );
                INSERT INTO __ValidarCodigosProducto(Valido)
                SELECT CASE WHEN
                    (SELECT COUNT(*) FROM Productos)=(SELECT COUNT(*) FROM __CodigosProductoNuevos)
                    AND (SELECT COUNT(*) FROM Productos)=(SELECT COUNT(*) FROM CodigosAnterioresProducto)
                    AND NOT EXISTS(SELECT 1 FROM Productos p JOIN __CodigosProductoNuevos m ON p.Id=m.ProductoId WHERE p.CodigoInterno<>m.CodigoNuevo)
                    AND NOT EXISTS(SELECT 1 FROM Productos p JOIN Productos o ON o.Id<>p.Id AND o.CodigoBarras=p.CodigoInterno)
                    AND NOT EXISTS(SELECT 1 FROM Productos p JOIN CodigosAnterioresProducto a ON a.ProductoId<>p.Id AND a.CodigoAnterior=p.CodigoInterno)
                    AND NOT EXISTS(SELECT 1 FROM pragma_foreign_key_check)
                THEN 1 ELSE 0 END;
                DROP TABLE __ValidarCodigosProducto;
                DROP TABLE __CodigosProductoNuevos;

                CREATE TRIGGER Productos_CodigoInterno_Inmutable BEFORE UPDATE OF CodigoInterno ON Productos
                WHEN NEW.CodigoInterno IS NOT OLD.CodigoInterno BEGIN
                    SELECT RAISE(ABORT,'El codigo interno del producto es inmutable.');
                END;
                CREATE TRIGGER CodigosAnterioresProducto_NoEditar BEFORE UPDATE ON CodigosAnterioresProducto BEGIN
                    SELECT RAISE(ABORT,'El mapeo historico de codigos es inmutable.');
                END;
                CREATE TRIGGER CodigosAnterioresProducto_NoBorrar BEFORE DELETE ON CodigosAnterioresProducto BEGIN
                    SELECT RAISE(ABORT,'El mapeo historico de codigos es inmutable.');
                END;
                CREATE TRIGGER Productos_CodigosSinColision_Insertar BEFORE INSERT ON Productos
                WHEN EXISTS(SELECT 1 FROM Productos p WHERE p.Id<>NEW.Id AND (p.CodigoInterno=NEW.CodigoBarras OR p.CodigoBarras=NEW.CodigoInterno))
                    OR EXISTS(SELECT 1 FROM CodigosAnterioresProducto a WHERE a.ProductoId<>NEW.Id AND (a.CodigoAnterior=NEW.CodigoInterno OR a.CodigoAnterior=NEW.CodigoBarras))
                BEGIN SELECT RAISE(ABORT,'Codigo interno o alias de otro producto: coincidencia ambigua.'); END;
                CREATE TRIGGER Productos_CodigosSinColision_Editar BEFORE UPDATE OF CodigoBarras ON Productos
                WHEN NEW.CodigoBarras IS NOT OLD.CodigoBarras AND (
                    EXISTS(SELECT 1 FROM Productos p WHERE p.Id<>NEW.Id AND p.CodigoInterno=NEW.CodigoBarras)
                    OR EXISTS(SELECT 1 FROM CodigosAnterioresProducto a WHERE a.ProductoId<>NEW.Id AND a.CodigoAnterior=NEW.CodigoBarras)
                )
                BEGIN SELECT RAISE(ABORT,'Codigo de barras reservado como codigo interno o alias de otro producto.'); END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Esta conversión conserva alias y referencias emitidas. Para recuperar la versión anterior debe restaurarse el respaldo completo previo, junto con su versión de aplicación.");
        }
    }
}
