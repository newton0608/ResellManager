namespace ResellManager.Application.Common;

public static class CodigosInternos
{
    public const string PrefijoPedido = "PED-";
    public const string PrefijoVenta = "VEN-";
    public const string PrefijoCompra = "COM-";
    public const string PrefijoProducto = "PRO-";

    public static string CrearCodigoProducto(long numero)
    {
        if (numero <= 0) throw new ArgumentOutOfRangeException(nameof(numero));
        return PrefijoProducto + numero.ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string CrearCodigoPedido() =>
        PrefijoPedido + Guid.NewGuid().ToString("N").ToUpperInvariant();

    public static string CrearCodigoVenta() =>
        PrefijoVenta + Guid.NewGuid().ToString("N").ToUpperInvariant();

    public static string CrearCodigoCompra() =>
        PrefijoCompra + Guid.NewGuid().ToString("N").ToUpperInvariant();
}
