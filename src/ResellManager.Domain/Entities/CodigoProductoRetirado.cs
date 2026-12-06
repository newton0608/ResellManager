namespace ResellManager.Domain.Entities;

// Identificador emitido conservado sin FK al maestro eliminado.
public sealed class CodigoProductoRetirado
{
    public string Codigo { get; set; } = "";
    public int ProductoId { get; set; }
    public string UsuarioId { get; set; } = "";
    public DateTime RegistradoUtc { get; set; }
}
