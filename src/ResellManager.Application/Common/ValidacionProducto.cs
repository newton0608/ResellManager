using ResellManager.Application.DTOs;
using ResellManager.Domain.Enums;
namespace ResellManager.Application.Common;

public static class ValidacionProducto
{
    public static bool EsCalzado(int categoriaId,IReadOnlyList<CategoriaDto> categorias)
    {
        var c=categorias.FirstOrDefault(x=>x.Id==categoriaId);
        return c?.TipoProducto==TipoProductoCategoria.Calzado || c?.CategoriaPadreId is {} id && categorias.Any(p=>p.Id==id&&p.TipoProducto==TipoProductoCategoria.Calzado);
    }
    public static IEnumerable<(string Campo,int Limite,string? Valor,string? Original)> Campos(ProductoInput p,ProductoDto? anterior=null)
    {
        yield return (nameof(p.Nombre),150,p.Nombre,anterior?.Nombre);
        yield return (nameof(p.Marca),60,p.Marca,anterior?.Marca);
        yield return (nameof(p.Modelo),80,p.Modelo,anterior?.Modelo);
        yield return (nameof(p.Color),40,p.Color,anterior?.Color);
        if(!p.EsCalzado)yield return(nameof(p.Talla),15,p.Talla,anterior?.Talla);
    }
    public static bool MismaTalla(ProductoInput p,ProductoDto a)=>p.Talla==a.Talla&&p.TipoTalla==a.TipoTalla
        && TallasCalzado.Normalizar(p.TallaHombre)==(a.TallaHombre is {} m?TallasCalzado.Canonica(m):null)
        && TallasCalzado.Normalizar(p.TallaMujer)==(a.TallaMujer is {} w?TallasCalzado.Canonica(w):null);
    public static IReadOnlyList<string> Errores(ProductoInput p,ProductoDto? anterior=null)
    {
        var errores=new List<string>();
        foreach(var (campo,limite,valor,original) in Campos(p,anterior))
            if(valor?.Length>limite&&(anterior is null||valor!=original))errores.Add($"{campo}: máximo {limite} caracteres. Tiene {valor.Length}. Corrige el valor completo o conserva exactamente el histórico sin modificar.");
        var misma=anterior is not null&&MismaTalla(p,anterior);
        // Excepción histórica exclusivamente para una talla convencional intacta en su categoría original.
        if(!(misma&&anterior!.CategoriaId==p.CategoriaId) && TallasCalzado.Validar(p) is {} error)errores.Add(error);
        if(anterior is not null&&anterior.CategoriaId!=p.CategoriaId&&!misma
            &&(!string.IsNullOrWhiteSpace(anterior.Talla)||anterior.TallaHombre.HasValue||anterior.TallaMujer.HasValue)&&!p.ConfirmarCambioTalla)
            errores.Add("Confirma explícitamente la corrección de talla al cambiar categoría. La talla anterior se conserva hasta confirmar.");
        return errores;
    }
}
