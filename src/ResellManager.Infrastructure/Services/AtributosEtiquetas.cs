using System.Globalization;
using System.Text;
using System.Text.Json;
using ResellManager.Domain.Entities;

namespace ResellManager.Infrastructure.Services;

internal static class AtributosEtiquetas
{
    internal static string Describir(Producto producto, string? extrasJson)
    {
        var valores=new Dictionary<string,(string Nombre,string Valor)>(StringComparer.Ordinal);
        void Agregar(string clave,string nombre,string? valor)
        {
            if(!string.IsNullOrWhiteSpace(valor))valores.TryAdd(clave,(nombre,valor.Trim()));
        }
        Agregar("color","Color",producto.Color);Agregar("talla","Talla",ResellManager.Application.Common.TallasCalzado.Mostrar(producto));
        Agregar("capacidad","Capacidad",producto.ContenidoMl is {} ml?ml.ToString("0.################",CultureInfo.InvariantCulture)+" ml":null);
        Agregar("peso","Peso",producto.PesoGramos is {} gramos?gramos.ToString("0.################",CultureInfo.InvariantCulture)+" g":null);
        Agregar("presentacion","Presentación",producto.Presentacion);
        if(extrasJson is not null)
            foreach(var a in (JsonSerializer.Deserialize<Dictionary<string,string>>(extrasJson)??[]).OrderBy(x=>x.Key,StringComparer.OrdinalIgnoreCase))
            {
                var clave=Normalizar(a.Key);
                clave=clave switch{"contenido ml" or "contenido" or "capacidad"=>"capacidad","peso g" or "peso gramos" or "peso"=>"peso",_=>clave};
                Agregar(clave,clave switch{"capacidad"=>"Capacidad","peso"=>"Peso","presentacion"=>"Presentación",_=>a.Key.Trim()},a.Value);
            }
        return string.Join(" · ",valores.Values.Select(x=>x.Nombre+": "+x.Valor));
    }
    private static string Normalizar(string clave)=>new string(clave.Trim().Normalize(NormalizationForm.FormD)
        .Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();
}
