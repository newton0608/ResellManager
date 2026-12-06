using System.Globalization;
using System.Text.RegularExpressions;
using ResellManager.Application.DTOs;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;

namespace ResellManager.Application.Common;

public static partial class TallasCalzado
{
    [GeneratedRegex(@"^[0-9]+([.,][0-9])?$", RegexOptions.CultureInvariant)]
    private static partial Regex Numero();
    public static bool Intentar(string? texto, out decimal valor)
    {
        valor = 0;
        var valido = texto is not null && Numero().IsMatch(texto.Trim())
            && decimal.TryParse(texto.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor) && valor > 0;
        if (valido && decimal.Truncate(valor) == valor) valor = decimal.Truncate(valor);
        return valido;
    }
    public static string Canonica(decimal valor) => valor.ToString("0.#", CultureInfo.InvariantCulture);
    public static string? Normalizar(string? texto) => Intentar(texto, out var v) ? Canonica(v) : texto?.Trim();
    public static string? Validar(ProductoInput x)
    {
        const string error = "Las tallas de calzado requieren números positivos, enteros o con un decimal (ej. 5.5). No incluyas M, W, signos ni barras.";
        if (!Enum.IsDefined(x.TipoTalla)) return "Tipo de talla inválido.";
        if (!x.EsCalzado)
            return x.TipoTalla != TipoTallaCalzado.Convencional || x.TallaHombre is not null || x.TallaMujer is not null ? "Las tallas estructuradas requieren una categoría de Calzado." : null;
        if (x.TipoTalla == TipoTallaCalzado.Convencional)
            return x.TallaHombre is not null || x.TallaMujer is not null || !Intentar(x.Talla, out _) ? error : null;
        if (!string.IsNullOrWhiteSpace(x.Talla)) return "Usa los campos separados de hombre/mujer; vacía la talla convencional.";
        var hombre = x.TipoTalla is TipoTallaCalzado.Hombre or TipoTallaCalzado.Unisex;
        var mujer = x.TipoTalla is TipoTallaCalzado.Mujer or TipoTallaCalzado.Unisex;
        return (hombre ? !Intentar(x.TallaHombre, out _) : x.TallaHombre is not null)
            || (mujer ? !Intentar(x.TallaMujer, out _) : x.TallaMujer is not null) ? error : null;
    }
    public static string? Mostrar(string? convencional, TipoTallaCalzado tipo, decimal? hombre, decimal? mujer) => tipo switch
    {
        TipoTallaCalzado.Hombre => hombre is {} m ? "M" + Canonica(m) : null,
        TipoTallaCalzado.Mujer => mujer is {} w ? "W" + Canonica(w) : null,
        TipoTallaCalzado.Unisex => hombre is {} m && mujer is {} w ? "M" + Canonica(m) + "/W" + Canonica(w) : null,
        _ => convencional
    };
    public static string? Mostrar(Producto p) => Mostrar(p.Talla, p.TipoTalla, p.TallaHombre, p.TallaMujer);
    public static string? Mostrar(ProductoInput p) => Mostrar(p.EsCalzado ? Normalizar(p.Talla) : p.Talla, p.TipoTalla,
        Intentar(p.TallaHombre, out var m) ? m : null, Intentar(p.TallaMujer, out var w) ? w : null);
}
