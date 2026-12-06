using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Services;
using ResellManager.Web.Components.Productos;
using ResellManager.Web.Endpoints;

namespace ResellManager.Tests;

public sealed class TallasCalzadoTests
{
    internal static ProductoInput Datos(int categoria, TipoTallaCalzado tipo=TipoTallaCalzado.Unisex, string? talla=null,string? m="6",string? w="8") =>
        new(null,"Calzado sintético",null,"Fabricante","Modelo", "Negro",talla,100,categoria) { EsCalzado=true,TipoTalla=tipo,TallaHombre=m,TallaMujer=w };
    internal static async Task MarcarCalzado(TestDatabase t)
    {t.Categoria.TipoProducto=TipoProductoCategoria.Calzado;await t.Db.SaveChangesAsync();}
    [Theory]
    [InlineData("6","6")][InlineData("5.5","5.5")][InlineData("5,5","5.5")][InlineData("06.0","6")][InlineData("0.1","0.1")][InlineData(" 7,5 ","7.5")]
    public void Numeros_Exactos_Canonicos_SinConversion(string entrada,string canonica)
    {
        Assert.True(TallasCalzado.Intentar(entrada,out var n));Assert.Equal(canonica,TallasCalzado.Canonica(n));
        Assert.Null(TallasCalzado.Validar(Datos(1,m:entrada)));
        Assert.Equal("M"+canonica+"/W8",TallasCalzado.Mostrar(Datos(1,m:entrada)));
    }
    [Theory]
    [InlineData(null)][InlineData("")][InlineData("0")][InlineData("-6")][InlineData("+6")][InlineData("6e0")][InlineData("6.55")][InlineData("6,55")][InlineData("M6")][InlineData("M6/W8")][InlineData("6..5")][InlineData("6,5.0")][InlineData("NaN")][InlineData("Infinity")][InlineData("6.")][InlineData(".5")][InlineData("6 5")][InlineData("６")]
    public void EntradasInvalidas_ValidacionCompartida_FormularioYApi(string? valor)
    {
        var input=Datos(1,m:valor);
        Assert.NotNull(TallasCalzado.Validar(input));
        var modelo=new ProductoFormModel {Nombre="Prueba",CategoriaId=1,EsCalzado=true,TipoTalla=TipoTallaCalzado.Unisex,TallaHombre=valor,TallaMujer="8"};
        Assert.Contains(modelo.Validate(new ValidationContext(modelo)),x=>x.MemberNames.Contains(nameof(modelo.TallaHombre)));
        Assert.NotEmpty(ImportacionTemporalProductosEndpoints.Revisar(input,[new(1,"Calzado",null){TipoProducto=TipoProductoCategoria.Calzado}],[]).Errores);
    }
    [Theory]
    [InlineData(TipoTallaCalzado.Hombre,"6",null,"M6")]
    [InlineData(TipoTallaCalzado.Mujer,null,"8.5","W8.5")]
    [InlineData(TipoTallaCalzado.Unisex,"6,5","8","M6.5/W8")]
    public async Task AltaEdicion_DecimalesSeparados_StockUnico_BusquedaYFiltros(TipoTallaCalzado tipo,string? hombre,string? mujer,string visible)
    {
        await using var t=await TestDatabase.CreateAsync();await MarcarCalzado(t);var s=new ProductoService(t.Db);
        var r=await s.CrearAsync(Datos(t.Categoria.Id,tipo,m:hombre,w:mujer));Assert.True(r.IsSuccess,r.ErrorMessage);
        var p=r.Value!;Assert.Equal(visible,p.TallaVisible);Assert.Null(p.Talla);
        Assert.Contains((await s.BuscarAsync(hombre??mujer!)),x=>x.Id==p.Id);
        if(mujer is not null)Assert.Contains((await s.ListarFiltradosAsync(new(Talla:mujer))).Items,x=>x.Id==p.Id);
        Assert.Empty(await t.Db.UnidadesInventario.Where(x=>x.ProductoId==p.Id).ToListAsync());
        var editado=await s.EditarAsync(p.Id,Datos(t.Categoria.Id,tipo,m:hombre,w:mujer) with {VersionEsperada=p.Version,PrecioSugerido=110});
        Assert.True(editado.IsSuccess,editado.ErrorMessage);Assert.Equal(visible,editado.Value!.TallaVisible);
        var etiquetas=new EtiquetasService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System);
        var lote=await etiquetas.PrepararAsync([new(p.Id,2)],new(),"calzado-etiqueta");Assert.True(lote.IsSuccess,lote.ErrorMessage);
        Assert.Contains("Talla: "+visible,lote.Value!.Filas.Single().Atributos);Assert.Equal(2,lote.Value.Total);
    }
    [Fact]
    public async Task Convencional_Numerica_Compatible_RopaLibre_HistoricaSinReclasificar()
    {
        await using var t=await TestDatabase.CreateAsync();await MarcarCalzado(t);var s=new ProductoService(t.Db);
        var r=await s.CrearAsync(Datos(t.Categoria.Id,TipoTallaCalzado.Convencional,"05,5",null,null));
        Assert.True(r.IsSuccess,r.ErrorMessage);Assert.Equal("5.5",r.Value!.Talla);
        var categoriaRopa=(await new CategoriaService(t.Db).CrearAsync(new("Ropa",null))).Value!;
        var ropa=await s.CrearAsync(Datos(categoriaRopa.Id,TipoTallaCalzado.Convencional,"XL",null,null) with {EsCalzado=false});
        Assert.True(ropa.IsSuccess,ropa.ErrorMessage);Assert.Equal("XL",ropa.Value!.TallaVisible);
        var anterior=t.Producto;await t.Db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Productos SET Talla={"Fabricante EU especial"} WHERE Id={anterior.Id}");await t.Db.Entry(anterior).ReloadAsync();
        var dto=(await s.ObtenerPorIdAsync(anterior.Id)).Value!;Assert.True(dto.EsCalzado);Assert.Equal(TipoTallaCalzado.Convencional,dto.TipoTalla);
        var modelo=ProductoFormModel.FromDto(dto);modelo.Nombre="Corregir descripción, no talla";
        Assert.True((await s.EditarAsync(dto.Id,modelo.ToInput())).IsSuccess);Assert.Equal("Fabricante EU especial",(await s.ObtenerPorIdAsync(dto.Id)).Value!.Talla);
        modelo.EsCalzado=false;modelo.Talla="EU modificada";Assert.False((await s.EditarAsync(dto.Id,modelo.ToInput() with {VersionEsperada=null})).IsSuccess);
        modelo.Talla="38,5";Assert.True((await s.EditarAsync(dto.Id,modelo.ToInput() with {VersionEsperada=null})).IsSuccess);
    }
    [Fact]
    public async Task CamposPorTipo_Inválidos_NoPersisten_YEfDefiendeDecimal()
    {
        await using var t=await TestDatabase.CreateAsync();await MarcarCalzado(t);var s=new ProductoService(t.Db);
        foreach(var x in new[]{Datos(t.Categoria.Id,m:null),Datos(t.Categoria.Id,w:null),Datos(t.Categoria.Id,talla:"6"),Datos(t.Categoria.Id,TipoTallaCalzado.Hombre),Datos(t.Categoria.Id) with {EsCalzado=false,TallaHombre="M6"},Datos(t.Categoria.Id) with {TipoTalla=(TipoTallaCalzado)9}})
            Assert.False((await s.CrearAsync(x)).IsSuccess);
        Assert.Single(await t.Db.Productos.ToListAsync());
        t.Producto.EsCalzado=true;t.Producto.TipoTalla=TipoTallaCalzado.Hombre;t.Producto.TallaHombre=6.55m;
        await Assert.ThrowsAsync<InvalidOperationException>(()=>t.Db.SaveChangesAsync());
    }
}
