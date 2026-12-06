using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Services;
using ResellManager.Web.Components.Productos;
using ResellManager.Web.Endpoints;
namespace ResellManager.Tests;

public sealed class ProductosLimitesTaxonomiaTests
{
    private static ProductoInput Input(int categoria)=>new(null,"Producto",null,"Marca","Modelo","Azul","XL",10,categoria);
    private static ProductoInput Campo(ProductoInput p,string campo,string valor)=>campo switch {"Nombre"=>p with{Nombre=valor},"Marca"=>p with{Marca=valor},"Modelo"=>p with{Modelo=valor},"Color"=>p with{Color=valor},_=>p with{Talla=valor}};
    [Theory]
    [InlineData("Nombre",150)][InlineData("Marca",60)][InlineData("Modelo",80)][InlineData("Color",40)][InlineData("Talla",15)]
    public async Task LimiteExacto_Excedido_AltaEdicionImportacion_UI_MismoContrato(string campo,int limite)
    {
        await using var t=await TestDatabase.CreateAsync();var s=new ProductoService(t.Db);var valido=Campo(Input(t.Categoria.Id),campo,new('A',limite));var invalido=Campo(valido,campo,new('A',limite+1));
        var r=await s.CrearAsync(valido);Assert.True(r.IsSuccess,r.ErrorMessage);var id=r.Value!.Id;
        Assert.False((await s.CrearAsync(invalido)).IsSuccess);Assert.False((await s.EditarAsync(id,invalido)).IsSuccess);
        Assert.Equal(new string('A',limite),typeof(ProductoDto).GetProperty(campo)!.GetValue((await s.ObtenerPorIdAsync(id)).Value));
        Assert.Contains(ImportacionTemporalProductosEndpoints.Revisar(invalido,[new(t.Categoria.Id,"General",null)],[]).Errores,e=>e.Contains($"{limite}"));
        var m=ProductoFormModel.FromDto(r.Value);typeof(ProductoFormModel).GetProperty(campo)!.SetValue(m,new string('A',limite+1));
        Assert.Contains(m.Validate(new(m)),x=>x.ErrorMessage!.Contains($"{limite}"));
    }
    [Fact]
    public async Task HistoricosExcedidos_ConservarExactamente_EditablesSoloPorCorreccionExplicita_NoTrunca()
    {
        await using var t=await TestDatabase.CreateAsync();var p=t.Producto;p.Nombre=new('N',151);p.Marca=new('M',61);p.Modelo=new('X',81);p.Color=new('C',41);p.Talla=new('T',16);await t.Db.SaveChangesAsync();
        var servicio=new ProductoService(t.Db);var dto=(await servicio.ObtenerPorIdAsync(p.Id)).Value!;var modelo=ProductoFormModel.FromDto(dto);
        modelo.Descripcion="Solo descripción";var r=await servicio.EditarAsync(p.Id,modelo.ToInput());Assert.True(r.IsSuccess,r.ErrorMessage);
        Assert.Equal(dto.Nombre,r.Value!.Nombre);Assert.Equal(dto.Marca,r.Value.Marca);Assert.Equal(dto.Modelo,r.Value.Modelo);Assert.Equal(dto.Color,r.Value.Color);Assert.Equal(dto.Talla,r.Value.Talla);
        modelo=ProductoFormModel.FromDto(r.Value);modelo.Marca+="x";Assert.False((await servicio.EditarAsync(p.Id,modelo.ToInput())).IsSuccess);
        modelo.Marca="Corregida";Assert.True((await servicio.EditarAsync(p.Id,modelo.ToInput())).IsSuccess);
        Assert.Equal(151,(await servicio.ObtenerPorIdAsync(p.Id)).Value!.Nombre.Length);
    }
    [Fact]
    public async Task Taxonomia_PadreOHijaEstable_RenombrarNoCambiaRegla_BooleanoClienteNoDecide()
    {
        await using var t=await TestDatabase.CreateAsync();var categorias=new CategoriaService(t.Db);
        var raiz=(await categorias.CrearAsync(new("Zapatos",null){TipoProducto=TipoProductoCategoria.Calzado})).Value!;
        var hija=(await categorias.CrearAsync(new("Adultos",null,raiz.Id))).Value!;
        var proteccion=(await categorias.CrearAsync(new("Equipo de protección",null))).Value!;
        var calzadoEspecifico=(await categorias.CrearAsync(new("Botas",null,proteccion.Id){TipoProducto=TipoProductoCategoria.Calzado})).Value!;
        var productos=new ProductoService(t.Db);
        Assert.False((await productos.CrearAsync(Input(hija.Id) with{EsCalzado=false})).IsSuccess);
        var unisex=await productos.CrearAsync(TallasCalzadoTests.Datos(hija.Id) with{EsCalzado=false});Assert.True(unisex.IsSuccess,unisex.ErrorMessage);Assert.True(unisex.Value!.EsCalzado);
        Assert.True((await categorias.EditarAsync(raiz.Id,new("Nombre distinto",null))).IsSuccess);
        Assert.False((await productos.CrearAsync(Input(hija.Id))).IsSuccess);
        Assert.True((await productos.CrearAsync(Input(proteccion.Id) with{EsCalzado=true})).IsSuccess); // XL alfanumérica, categoría manda
        Assert.True((await productos.CrearAsync(TallasCalzadoTests.Datos(calzadoEspecifico.Id))).IsSuccess);
        Assert.False((await productos.CrearAsync(TallasCalzadoTests.Datos(proteccion.Id))).IsSuccess);
    }
    [Fact]
    public async Task CategoriaYCambioTipo_NoBorranTallaDelBorrador_ServidorExigeConfirmacion()
    {
        await using var t=await TestDatabase.CreateAsync();var s=new ProductoService(t.Db);var ropa=(await s.CrearAsync(Input(t.Categoria.Id))).Value!;
        var calzado=(await new CategoriaService(t.Db).CrearAsync(new("Calzado",null){TipoProducto=TipoProductoCategoria.Calzado})).Value!;
        var categorias=await new CategoriaService(t.Db).ListarAsync();var modelo=ProductoFormModel.FromDto(ropa);modelo.PrepararSeleccionCategoria(categorias);modelo.CategoriaPrincipalId=calzado.Id;modelo.SeleccionarCategoriaPrincipal();
        Assert.True(modelo.EsCalzado);Assert.Equal("XL",modelo.Talla);Assert.False((await s.EditarAsync(ropa.Id,modelo.ToInput())).IsSuccess);
        modelo.Talla="6,5";Assert.False((await s.EditarAsync(ropa.Id,modelo.ToInput())).IsSuccess);
        modelo.ConfirmarCambioTalla=true;var r=await s.EditarAsync(ropa.Id,modelo.ToInput());Assert.True(r.IsSuccess,r.ErrorMessage);Assert.Equal("6.5",r.Value!.Talla);
    }
    [Fact]
    public async Task DecimalExacto_NoUsaRealNiFloat_ConservaValorCompletoYBuscaCualquierCampo()
    {
        await using var t=await TestDatabase.CreateAsync();await TallasCalzadoTests.MarcarCalzado(t);var s=new ProductoService(t.Db);
        const string numero="7922816251426433759354395033.5";
        var r=await s.CrearAsync(TallasCalzadoTests.Datos(t.Categoria.Id,m:numero,w:"8.1"));Assert.True(r.IsSuccess,r.ErrorMessage);
        Assert.Equal(decimal.Parse(numero,System.Globalization.CultureInfo.InvariantCulture),r.Value!.TallaHombre);
        Assert.Single((await s.BuscarAsync(numero)).Where(x=>x.Id==r.Value.Id));Assert.Single((await s.BuscarAsync("8,1")).Where(x=>x.Id==r.Value.Id));
        await using var cmd=t.Db.Database.GetDbConnection().CreateCommand();cmd.CommandText="SELECT typeof(TallaHombre) FROM Productos WHERE Id="+r.Value.Id;Assert.Equal("text",await cmd.ExecuteScalarAsync());
    }
}
