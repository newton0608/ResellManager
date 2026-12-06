namespace ResellManager.Domain.Entities;

public class Producto
{
    public int Id { get; set; }
    public bool Archivado { get; set; }
    public long Version { get; set; }
    public string CodigoInterno { get; set; } = string.Empty;
    public string? CodigoBarras { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string? Color { get; set; }
    public string? Talla { get; set; }
    public bool EsCalzado { get; set; }
    public ResellManager.Domain.Enums.TipoTallaCalzado TipoTalla { get; set; }
    public decimal? TallaHombre { get; set; }
    public decimal? TallaMujer { get; set; }

    public decimal? ContenidoMl { get; set; }
    public decimal? PesoGramos { get; set; }
    public string? Presentacion { get; set; }
    public string? ImagenPrincipalRuta { get; set; }
    public decimal PrecioSugerido { get; set; }
    public int CategoriaId { get; set; }

    public Categoria Categoria { get; set; } = null!;
    public ICollection<ProductoImagen> Imagenes { get; set; } = [];
    public ICollection<UnidadInventario> UnidadesInventario { get; set; } = [];
    public ICollection<DetalleCompra> DetallesCompra { get; set; } = [];
    public ICollection<DetallePedido> DetallesPedido { get; set; } = [];
}
