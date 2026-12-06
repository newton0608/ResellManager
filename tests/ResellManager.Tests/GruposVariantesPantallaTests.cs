using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Services;
using ResellManager.Web.Components.Pages;
using ResellManager.Web.Components.Productos;
using ResellManager.Web.Components.Layout;
namespace ResellManager.Tests;

public sealed class GruposVariantesPantallaTests
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    private static T Get<T>(object o,string n)=>(T)(o.GetType().GetField(n,Flags)?.GetValue(o)??o.GetType().GetProperty(n,Flags)!.GetValue(o))!;
    private static void Set(object o,string n,object? v){if(o.GetType().GetField(n,Flags) is {} f)f.SetValue(o,v);else o.GetType().GetProperty(n,Flags)!.SetValue(o,v);}
    private static async Task Call(object o,string n,params object[] args){if(o.GetType().GetMethod(n,Flags)!.Invoke(o,args) is Task t)await t;}
    private static GruposVariantesPagina Pantalla(TestDatabase t,IGrupoVariantesService grupos)
    {
        var p=new GruposVariantesPagina();Set(p,"Grupos",grupos);Set(p,"Productos",new ProductoOperacionesService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System));Set(p,"CategoriasService",new CategoriaService(t.Db));return p;
    }
    [Fact]
    public async Task VistaAgrupada_NotificaBloqueoAlPadre_DuranteLecturaYDialogo_SeLiberaAlCancelar()
    {
        await using var t=await TestDatabase.CreateAsync();using var archivos=new GruposVariantesGestionTests.Archivos();
        var componente=new ProductosVistaAgrupada();Set(componente,"Grupos",GruposVariantesGestionTests.Servicio(t.Db,archivos.Storage));
        Set(componente,"Logger",Microsoft.Extensions.Logging.Abstractions.NullLogger<ProductosVistaAgrupada>.Instance);
        var estados=new List<bool>();Set(componente,"OcupadoChanged",EventCallback.Factory.Create<bool>(new object(),(bool estado)=>estados.Add(estado)));
        await Call(componente,"OnInitializedAsync");Assert.Equal(new[]{true,false},estados);
        var producto=(await new ProductoService(t.Db).ObtenerPorIdAsync(t.Producto.Id)).Value!;
        await Call(componente,"AbrirIndividual",producto);Assert.True(estados[^1]);await Call(componente,"CancelarGestion");Assert.False(estados[^1]);
        var actualizados=0;Set(componente,"Actualizados",EventCallback.Factory.Create<ProductoGestionResultado>(new object(),(ProductoGestionResultado r)=>actualizados++));
        await Call(componente,"Guardado",new ProductoGestionResultado([producto.Id],AccionProducto.Precio));Assert.Equal(1,actualizados);Assert.False(estados[^1]);componente.Dispose();
    }

    [Fact]
    public async Task Pestañas_SinGrupoSelecciona_CreaSoloAlConfirmar_ActualizaContadores_YEnlacesConGrupo()
    {
        await using var t=await TestDatabase.CreateAsync();using var f=new GruposVariantesGestionTests.Archivos();var s=GruposVariantesGestionTests.Servicio(t.Db,f.Storage);
        t.Producto.Talla="S";var b=await t.CrearProductoAsync("PRO-B");b.Talla="M";await t.Db.SaveChangesAsync();
        var p=Pantalla(t,s);await Call(p,"OnInitializedAsync");Assert.Equal(2,Get<ContadoresGruposDto>(p,"Contadores").SinGrupo);
        await Call(p,"CambiarPestana",1);Assert.Equal(2,Get<List<MiembroVarianteDto>>(p,"Explorados").Count);
        await Call(p,"ElegirPagina");await Call(p,"CrearConCandidatos");Assert.Equal(2,Get<Dictionary<int,ProductoDto>>(p,"Miembros").Count);Assert.Empty(await t.Db.VinculosVariantes.ToArrayAsync());
        Set(p,"Nombre","Grupo revisado");Set(p,"Confirmacion",1);await Call(p,"Guardar");
        Assert.Equal(2,Get<ContadoresGruposDto>(p,"Contadores").ConGrupo);Assert.Empty(Get<Dictionary<int,ProductoDto>>(p,"Candidatos"));Assert.Single(await t.Db.GruposVariantes.ToArrayAsync());
        await Call(p,"CambiarPestana",2);Assert.Equal(2,Get<List<MiembroVarianteDto>>(p,"Explorados").Count);Assert.All(Get<List<MiembroVarianteDto>>(p,"Explorados"),m=>Assert.Equal("Grupo revisado",m.NombreGrupo));
    }
    [Fact]
    public async Task Incorporar_ConservaMiembrosDestino_NoVinculaAntesDeConfirmar_YCancelarConservaDatos()
    {
        await using var t=await TestDatabase.CreateAsync();using var f=new GruposVariantesGestionTests.Archivos();var s=GruposVariantesGestionTests.Servicio(t.Db,f.Storage);
        t.Producto.Talla="S";var b=await t.CrearProductoAsync("PRO-B");b.Talla="M";await t.Db.SaveChangesAsync();
        var g=(await s.GuardarAsync(null,null,"Destino",[new(t.Producto.Id,t.Producto.Version)])).Value!;
        var p=Pantalla(t,s);await Call(p,"OnInitializedAsync");await Call(p,"CambiarPestana",1);await Call(p,"ElegirPagina");Set(p,"Destino",g.Id);await Call(p,"IncorporarDestino");
        Assert.Equal(2,Get<Dictionary<int,ProductoDto>>(p,"Miembros").Count);Assert.Single(await t.Db.VinculosVariantes.ToArrayAsync());
        await Call(p,"Cerrar");Assert.Single(await t.Db.VinculosVariantes.ToArrayAsync());Assert.Equal(2,await t.Db.Productos.CountAsync());
        Set(p,"Destino",Guid.NewGuid());await Call(p,"IncorporarDestino");Assert.NotNull(Get<string?>(p,"Error"));Assert.Empty(Get<Dictionary<int,ProductoDto>>(p,"Miembros"));Assert.Single(await t.Db.VinculosVariantes.ToArrayAsync());
        Set(p,"Destino",g.Id);await Call(p,"IncorporarDestino");Set(p,"Confirmacion",1);await Call(p,"Guardar");Assert.Equal(2,await t.Db.VinculosVariantes.CountAsync());
    }
    [Fact]
    public async Task BorradorAgregarVariante_PrecargaComercial_NoCopiaCodigoNiTallaNiExcepcionHistorica()
    {
        var dto=new ProductoDto(1,"PRO-000001","COMERCIAL","Original",null,"Marca","Modelo 6","Azul","6",100,1,"Calzado"){EsCalzado=true,Version=7};
        var m=ProductoFormModel.FromDto(dto);m.PrepararNuevaVariante();Assert.Null(m.Original);Assert.Null(m.VersionEsperada);Assert.Null(m.CodigoBarras);Assert.Null(m.Talla);Assert.Equal("Original",m.Nombre);Assert.Equal(100,m.PrecioSugerido);
        m.Nombre=new('A',151);m.Talla="7";Assert.Contains(m.Validate(new(m)),e=>e.ErrorMessage!.Contains("150"));
        await Task.CompletedTask;
    }
    [Fact]
    public async Task Render_NavegacionSubmenu_ContadoresVisibles_NoUsaOriginalParaMiniatura()
    {
        var servicios=new ServiceCollection().AddLogging().AddSingleton<NavigationManager>(new Navegacion());await using var sp=servicios.BuildServiceProvider();
        await using var renderer=new HtmlRenderer(sp,sp.GetRequiredService<ILoggerFactory>());
        var nav=await renderer.Dispatcher.InvokeAsync(async()=>(await renderer.RenderComponentAsync<NavMenu>()).ToHtmlString());
        Assert.Contains("href=\"/productos/grupos\"",nav);Assert.Contains("aria-label=\"Productos\"",nav);
        var contador=await renderer.Dispatcher.InvokeAsync(async()=>(await renderer.RenderComponentAsync<ContadorProducto>(ParameterView.FromDictionary(new Dictionary<string,object?> { ["Campo"]="Marca",["Valor"]=new string('M',61),["Original"]=new string('M',61),["Limite"]=60}))).ToHtmlString());
        Assert.Contains("61/60",WebUtility.HtmlDecode(contador));Assert.Contains("histórico",WebUtility.HtmlDecode(contador));
        var imagen=await renderer.Dispatcher.InvokeAsync(async()=>(await renderer.RenderComponentAsync<ImagenProducto>(ParameterView.FromDictionary(new Dictionary<string,object?>{["ProductoId"]=1,["Referencia"]="productos/1/foto.webp",["Miniatura"]=true,["Nombre"]="Variante"}))).ToHtmlString());
        Assert.Contains("/miniatura?v=",imagen);Assert.Contains("loading=\"lazy\"",imagen);Assert.DoesNotContain("/imagen?",imagen);
    }
    private sealed class Navegacion:NavigationManager{public Navegacion(){Initialize("https://localhost/","https://localhost/productos");}protected override void NavigateToCore(string uri,bool forceLoad){}}
}
