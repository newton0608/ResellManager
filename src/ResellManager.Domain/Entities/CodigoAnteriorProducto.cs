namespace ResellManager.Domain.Entities;

// Mapeo inmutable de la conversión; los lotes y documentos emitidos conservan su código original.
public sealed class CodigoAnteriorProducto
{
    public string CodigoAnterior { get; set; } = "";
    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;
    public string CodigoNuevo { get; set; } = "";
    public string Migracion { get; set; } = "";
    public DateTime RegistradoUtc { get; set; }
}
