using ResellManager.Domain.Enums;

namespace ResellManager.Application.DTOs;

public sealed record DetalleCompraInput(
    int ProductoId,
    int Cantidad,
    decimal CostoUnitarioMonedaOrigen,
    bool CostoConocido = true
);

public sealed record ComprobanteCompraInput(
    string? NumeroDocumento,
    DateOnly Fecha,
    string RutaDocumento,
    string? Observaciones
);

public sealed record CompraInput(
    string CodigoInterno,
    DateOnly FechaCompra,
    DateOnly? FechaIngreso,
    OrigenCompra Origen,
    int ProveedorId,
    string? Observaciones,
    IReadOnlyCollection<DetalleCompraInput> Detalles,
    ComprobanteCompraInput? Comprobante
)
{
    public MonedaCompra Moneda { get; init; } = MonedaCompra.GTQ;
    public decimal TipoCambio { get; init; } = 1m;
    public decimal? TipoCambioReferencia { get; init; }
    public DateOnly? FechaTipoCambioReferencia { get; init; }
    public string? FuenteTipoCambio { get; init; }
}

public sealed record DetalleCompraDto(
    int Id,
    int ProductoId,
    string Producto,
    int Cantidad,
    decimal CostoUnitario,
    decimal Subtotal
)
{
    public bool CostoConocido { get; init; } = true;
    public decimal CostoUnitarioMonedaOrigen { get; init; }
    public decimal SubtotalMonedaOrigen { get; init; }
}

public sealed record CompraDto(
    int Id,
    string CodigoInterno,
    DateOnly FechaCompra,
    OrigenCompra Origen,
    decimal Total,
    string? Observaciones,
    int ProveedorId,
    string Proveedor,
    IReadOnlyCollection<DetalleCompraDto> Detalles,
    string? RutaComprobante
)
{
    public MonedaCompra Moneda { get; init; } = MonedaCompra.GTQ;
    public decimal TipoCambio { get; init; } = 1m;
    public decimal? TipoCambioReferencia { get; init; }
    public DateOnly? FechaTipoCambioReferencia { get; init; }
    public string? FuenteTipoCambio { get; init; }
    public decimal TotalMonedaOrigen { get; init; }
    public ResumenRecepcionCompraDto? Recepcion { get; init; }
}

public sealed record ResumenRecepcionCompraDto(
    int Total, int Recibidas, int Compradas, int EnTransito, int Perdidas
)
{
    public int Pendientes => Compradas + EnTransito;
}

public sealed record ComprobanteCompraDto(
    int Id,
    int CompraId,
    string? NumeroDocumento,
    DateOnly Fecha,
    string RutaDocumento,
    string? Observaciones
);

public sealed record RecepcionMercanciaInput(
    DateOnly FechaRecepcion,
    IReadOnlyCollection<int> UnidadInventarioIds
);

public sealed record UnidadInventarioDto(
    int Id,
    string CodigoInterno,
    EstadoUnidadInventario Estado,
    DateOnly? FechaIngreso,
    decimal Costo,
    int ProductoId,
    string Producto,
    string CodigoProducto,
    int DetalleCompraId,
    OrigenCompra OrigenCompra,
    int? DetallePedidoReservaId,
    int? PedidoReservaId,
    int? ClienteReservaId,
    bool CostoConocido = true
)
{
    public string? Talla { get; init; }
    public ResellManager.Domain.Enums.TipoTallaCalzado TipoTalla { get; init; }
    public decimal? TallaHombre { get; init; }
    public decimal? TallaMujer { get; init; }
    public string? TallaVisible => ResellManager.Application.Common.TallasCalzado.Mostrar(Talla,TipoTalla,TallaHombre,TallaMujer);
}
