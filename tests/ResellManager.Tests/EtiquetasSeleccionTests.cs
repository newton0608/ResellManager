using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.HtmlRendering.Infrastructure;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Infrastructure.Services;
using ResellManager.Web.Components.Pages;
using ResellManager.Web.Components.Productos;
using ResellManager.Web.Components.Shared;
using static ResellManager.Tests.RevisionOperacionesTests;

namespace ResellManager.Tests;

public sealed class EtiquetasSeleccionTests
{
    [Theory]
    [InlineData("misa")]
    [InlineData("PRO-000001")]
    [InlineData("3574660239843")]
    [InlineData("PRO-ANTERIOR")]
    public async Task BusquedaManual_SeleccionaPorNombreParcialOCodigos_ConUnaCopia(string termino)
    {
        await using var t=await Datos();await using var v=await Vista.Crear(t);
        await v.PickerAsync("CambiarTextoAsync",new ChangeEventArgs{Value=termino});
        var producto=Assert.Single(Get<IReadOnlyList<ProductoDto>>(v.Picker,"Resultados"));
        Assert.Equal(t.Producto.Id,producto.Id);
        await v.PickerAsync("SeleccionarAsync",producto);await v.PaginaAsync("Agregar");
        var html=await v.Html();Assert.Contains("Total de etiquetas: 1",html);
        Assert.Matches("id=\"copias-etiqueta-1\"[^>]*value=\"1\"",html);
        Assert.Empty(await t.Db.LotesEtiquetas.ToListAsync());
    }

    [Theory]
    [InlineData("PRO-000001")]
    [InlineData("3574660239843")]
    [InlineData("PRO-ANTERIOR")]
    public async Task Scanner_SeleccionaSinAgregar_ProductoRepetidoNoDuplicaNiIncrementa(string codigo)
    {
        await using var t=await Datos();await using var v=await Vista.Crear(t);
        await v.Detectar(codigo);Assert.DoesNotContain("copias-etiqueta-1",await v.Html());
        Assert.Contains("Seleccionado:",await v.Html());
        await v.PaginaAsync("Agregar");await v.Copias(1,"5");
        await v.Detectar(codigo);await v.PaginaAsync("Agregar");
        var html=await v.Html();Assert.Contains("ya fue agregado",html);Assert.Contains("Total de etiquetas: 5",html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html,"id=\"copias-etiqueta-1\""));
        Assert.Matches("id=\"copias-etiqueta-1\"[^>]*value=\"5\"",html);
        Assert.Single(await t.Db.Productos.ToListAsync());Assert.Empty(await t.Db.UnidadesInventario.ToListAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CodigoInexistenteOAmbiguo_ConservaLoteYSeleccionSinCrearProductos(bool ambiguo)
    {
        await using var t=await Datos();var otro=await t.CrearProductoAsync("PRO-000002");otro.Nombre="Otra camisa";
        if(ambiguo)otro.CodigoBarras=t.Producto.CodigoInterno;
        await t.Db.SaveChangesAsync();await using var v=await Vista.Crear(t);
        await v.Detectar("PRO-ANTERIOR");await v.PaginaAsync("Agregar");await v.Copias(1,"5");
        var segundo=(await new ProductoService(t.Db).ObtenerPorIdAsync(otro.Id)).Value!;
        await v.PickerAsync("SeleccionarAsync",segundo);
        await v.Detectar(ambiguo?"PRO-000001":"NO-EXISTE");
        var html=await v.Html();Assert.Contains(ambiguo?"varios productos":"No hay un producto registrado",html);
        Assert.Contains("Total de etiquetas: 5",html);Assert.Contains("Seleccionado: <strong>Otra camisa",html);
        await v.PaginaAsync("Agregar");Assert.Contains("Total de etiquetas: 6",await v.Html());
        Assert.Equal(2,await t.Db.Productos.CountAsync());Assert.Empty(await t.Db.UnidadesInventario.ToListAsync());
    }

    [Fact]
    public async Task CancelarScanner_ConservaCopiasYSeleccion_DescartaResultadoTardio()
    {
        await using var t=await Datos();var otro=await t.CrearProductoAsync("PRO-000002");
        await using var v=await Vista.Crear(t);
        await v.Detectar("PRO-000001");await v.PaginaAsync("Agregar");await v.Copias(1,"5");
        await v.PickerAsync("SeleccionarAsync",(await new ProductoService(t.Db).ObtenerPorIdAsync(otro.Id)).Value!);
        await v.ScannerAsync("AbrirAsync");await v.ScannerAsync("CancelarAsync");
        await v.ScannerAsync("FinalizarEscaneo","detected","PRO-000001");
        Assert.Contains("Escaneo cancelado",await v.Html());await v.PaginaAsync("Agregar");
        Assert.Contains("Total de etiquetas: 6",await v.Html());
        Assert.Matches("id=\"copias-etiqueta-1\"[^>]*value=\"5\"",await v.Html());
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("1e0")]
    [InlineData("1001")]
    [InlineData("2147483648")]
    public async Task CopiasInvalidas_NoPreparanNiExportan_UnidadesPermanecenIntactas(string valor)
    {
        await using var t=await Datos();await using var v=await Vista.Crear(t);
        await v.Detectar("PRO-000001");await v.PaginaAsync("Agregar");await v.Copias(1,valor);
        Assert.Contains("pendiente; revisa las copias",await v.Html());
        Assert.Matches("<button[^>]*disabled[^>]*>Preparar y revisar etiquetas</button>",await v.Html());
        await v.PaginaAsync("Preparar");Assert.Contains("entre 1 y 1000",await v.Html());
        Assert.Empty(await t.Db.LotesEtiquetas.ToListAsync());Assert.Empty(await t.Db.UnidadesInventario.ToListAsync());
    }

    [Fact]
    public async Task EditarCopias_ActualizaTotal_PersistePorProducto_YExigeReprepararAlEditar()
    {
        await using var t=await Datos();var otro=await t.CrearProductoAsync("PRO-000002");
        await using var v=await Vista.Crear(t);
        await v.Detectar("PRO-000001");await v.PaginaAsync("Agregar");await v.Copias(1,"5");
        await v.PickerAsync("SeleccionarAsync",(await new ProductoService(t.Db).ObtenerPorIdAsync(otro.Id)).Value!);
        await v.PaginaAsync("Agregar");await v.Copias(otro.Id,"3");Assert.Contains("Total de etiquetas: 8",await v.Html());
        await v.PaginaAsync("Preparar");var lote=Assert.Single(await t.Db.LotesEtiquetas.ToListAsync());var json=lote.ContenidoJson;
        var datos=(await new EtiquetasService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System).ObtenerAsync(lote.Id)).Value!;
        Assert.Equal(8,datos.Total);Assert.Equal(new[]{5,3},datos.Filas.OrderBy(x=>x.ProductoId).Select(x=>x.Copias));
        Assert.Contains("Exportar Excel para NIIMBOT",await v.Html());
        await v.Copias(1,"7");Assert.Contains("Total de etiquetas: 10",await v.Html());
        Assert.DoesNotContain("Exportar Excel para NIIMBOT",await v.Html());
        Assert.Equal(json,(await t.Db.LotesEtiquetas.SingleAsync()).ContenidoJson);
        await v.PaginaAsync("Preparar");Assert.Equal(2,await t.Db.LotesEtiquetas.CountAsync());
    }

    [Fact]
    public async Task ImpresionDirecta_PreparaUnaVez_ConservaSeleccionYCopias_EditarExigeOtroLote()
    {
        await using var t=await Datos();var otro=await t.CrearProductoAsync("PRO-000002");
        await using var v=await Vista.Crear(t);
        await v.Detectar("PRO-000001");await v.PaginaAsync("Agregar");await v.Copias(1,"5");
        await v.PickerAsync("SeleccionarAsync",(await new ProductoService(t.Db).ObtenerPorIdAsync(otro.Id)).Value!);
        await v.PaginaAsync("AbrirImpresionDirecta");var original=Assert.Single(await t.Db.LotesEtiquetas.ToListAsync()).Id;
        await v.PaginaAsync("AbrirImpresionDirecta");
        Assert.Equal(original,Assert.Single(await t.Db.LotesEtiquetas.ToListAsync()).Id);
        Assert.Contains("Total de etiquetas: 5",await v.Html());Assert.Contains("Seleccionado:",await v.Html());
        await v.PaginaAsync("Agregar");Assert.Contains("Total de etiquetas: 6",await v.Html());
        await v.PaginaAsync("AbrirImpresionDirecta");Assert.Equal(2,await t.Db.LotesEtiquetas.CountAsync());
        Assert.Empty(await t.Db.ComandosFinancieros.Where(c=>c.Clave.StartsWith("etiquetas-b1:")).ToListAsync());
        Assert.Empty(await t.Db.UnidadesInventario.ToListAsync());
    }

    private static async Task<TestDatabase> Datos()
    {
        var t=await TestDatabase.CreateAsync("PRO-000001");t.Producto.Nombre="Camisa Polo";t.Producto.CodigoBarras="3574660239843";
        t.Db.CodigosAnterioresProducto.Add(new(){CodigoAnterior="PRO-ANTERIOR",ProductoId=t.Producto.Id,CodigoNuevo=t.Producto.CodigoInterno,Migracion="fixture"});
        await t.Db.SaveChangesAsync();return t;
    }

    private sealed class Vista : IAsyncDisposable
    {
        private readonly Activador activador=new();
        private readonly ServiceProvider servicios;
        private readonly Renderizador renderer;
        private HtmlRootComponent raiz;
        public ProductoBuscador Picker=>activador.Picker;
        private Vista(TestDatabase t)
        {
            var productos=new ProductoService(t.Db);
            // No hay providers externos ni servicio de alta: el flujo usa exclusivamente consultas locales.
            servicios=new ServiceCollection().AddLogging().AddSingleton(t.Db)
                .AddSingleton<IComponentActivator>(activador).AddSingleton<IJSRuntime,JSInerte>()
                .AddSingleton<NavigationManager>(new Navegacion()).AddSingleton<IProductoService>(productos)
                .AddSingleton<IConsultaProductoCodigoBarras>(productos)
                .AddSingleton<IEtiquetasService>(new EtiquetasService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System))
                .BuildServiceProvider();
            renderer=new(servicios,servicios.GetRequiredService<ILoggerFactory>());
        }
        public static async Task<Vista> Crear(TestDatabase t)
        {
            var v=new Vista(t);
            v.raiz=await v.renderer.Dispatcher.InvokeAsync(async()=>{var r=v.renderer.BeginRenderingComponent(typeof(EtiquetasPagina),ParameterView.Empty);await r.QuiescenceTask;return r;});return v;
        }
        public Task<string> Html()=>renderer.Dispatcher.InvokeAsync(()=>WebUtility.HtmlDecode(raiz.ToHtmlString()));
        private Task Invocar(object componente,string metodo,params object[] args)=>renderer.Dispatcher.InvokeAsync(async()=>{if(Call(componente,metodo,args) is Task task)await task;Call(componente,"StateHasChanged");});
        public Task PaginaAsync(string metodo,params object[] args)=>Invocar(activador.Pagina,metodo,args);
        public Task PickerAsync(string metodo,params object[] args)=>Invocar(Picker,metodo,args);
        public Task ScannerAsync(string metodo,params object[] args)=>Invocar(activador.Scanner,metodo,args);
        public async Task Detectar(string codigo){await ScannerAsync("AbrirAsync");await ScannerAsync("FinalizarEscaneo","detected",codigo);}
        public Task Copias(int id,string valor)=>PaginaAsync("CambiarCopias",id,new ChangeEventArgs{Value=valor});
#pragma warning disable BL0006
        public async ValueTask DisposeAsync(){await renderer.DisposeAsync();await servicios.DisposeAsync();}
#pragma warning restore BL0006
    }
#pragma warning disable BL0006
    private sealed class Renderizador(IServiceProvider servicios,ILoggerFactory logger):StaticHtmlRenderer(servicios,logger)
    {
        protected override IComponent ResolveComponentForRenderMode(Type tipo,int? padre,IComponentActivator activador,IComponentRenderMode modo)=>activador.CreateInstance(tipo);
    }
#pragma warning restore BL0006
    private sealed class Activador:IComponentActivator
    {
        public EtiquetasPagina Pagina=null!;public ProductoBuscador Picker=null!;public BarcodeScanner Scanner=null!;
        public IComponent CreateInstance(Type tipo)
        {
            var c=(IComponent)Activator.CreateInstance(tipo)!;
            if(c is EtiquetasPagina p)Pagina=p;if(c is ProductoBuscador b)Picker=b;if(c is BarcodeScanner s)Scanner=s;return c;
        }
    }
    private sealed class JSInerte:IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string id,object?[]? args)=>ValueTask.FromResult((T)(object)new ModuloInerte());
        public ValueTask<T> InvokeAsync<T>(string id,CancellationToken ct,object?[]? args)=>InvokeAsync<T>(id,args);
    }
    private sealed class ModuloInerte:IJSObjectReference
    {
        public ValueTask<T> InvokeAsync<T>(string id,object?[]? args)=>ValueTask.FromResult(id=="abrir"?(T)(object)"ready":default!);
        public ValueTask<T> InvokeAsync<T>(string id,CancellationToken ct,object?[]? args)=>InvokeAsync<T>(id,args);
        public ValueTask DisposeAsync()=>ValueTask.CompletedTask;
    }
}
