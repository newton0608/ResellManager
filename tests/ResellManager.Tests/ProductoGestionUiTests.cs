using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Web.Components.Productos;

namespace ResellManager.Tests;

public sealed class ProductoGestionUiTests
{
    private const BindingFlags Flags = BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    private static void Set(object o,string n,object v)=>o.GetType().GetProperty(n,Flags)!.SetValue(o,v);
    private static T Get<T>(object o,string n)=>(T)(o.GetType().GetField(n,Flags)?.GetValue(o)??o.GetType().GetProperty(n,Flags)!.GetValue(o))!;
    private static Task Call(object o,string n)=>(Task)o.GetType().GetMethod(n,Flags)!.Invoke(o,null)!;
    private static ProductoDto Producto(int id,string color)=>new(id,"PRO-"+id,null,"Producto "+id,null,null,null,color,"M",50,1,"Pruebas"){Version=3};

    [Fact]
    public async Task Individual_PorDefectoSoloUno_SubconjuntoExplicito_NoInfereColor_ConfirmaVersiones()
    {
        var servicio = new GestionFalsa();
        var dialogo = new ProductoGestionDialogo(); Set(dialogo,"Individual",Producto(1,"Azul")); Set(dialogo,"Gestion",servicio);
        Set(dialogo,"Logger",NullLogger<ProductoGestionDialogo>.Instance);
        await Call(dialogo,"OnInitializedAsync");
        Assert.Equal(new[]{1},Get<HashSet<int>>(dialogo,"Seleccion"));
        Assert.Equal(3,Get<IReadOnlyList<ProductoDto>>(dialogo,"Miembros").Count);
        dialogo.GetType().GetMethod("CambiarAlcance",Flags)!.Invoke(dialogo,[new ChangeEventArgs{Value="seleccion"}]);
        dialogo.GetType().GetMethod("Alternar",Flags)!.Invoke(dialogo,[3]);
        Assert.Equal(new[]{1,3},Get<HashSet<int>>(dialogo,"Seleccion").Order());
        await Call(dialogo,"Continuar"); Assert.Null(servicio.Aplicados); Assert.Equal(new[]{1,3},servicio.Revisados);
        await Call(dialogo,"Continuar"); Assert.Equal(new[]{1,3},servicio.Aplicados!.Select(x=>x.Id)); Assert.All(servicio.Aplicados!,x=>Assert.Equal(3,x.Version));
    }

    [Fact]
    public async Task Confirmacion_Ocupada_NoEnviaSolicitudesConcurrentes_YErrorConservaSeleccion()
    {
        var servicio = new GestionFalsa{Pendiente=new()}; var dialogo=new ProductoGestionDialogo();
        Set(dialogo,"Productos",new[]{Producto(1,"Azul"),Producto(9,"Rojo")}); Set(dialogo,"Gestion",servicio); Set(dialogo,"Logger",NullLogger<ProductoGestionDialogo>.Instance);
        await Call(dialogo,"OnInitializedAsync"); await Call(dialogo,"Continuar");
        var guardar=Call(dialogo,"Continuar"); await Call(dialogo,"Continuar"); Assert.Equal(1,servicio.Solicitudes);
        servicio.Pendiente.SetResult(ServiceResult<ProductoGestionResultado>.Failure("Fallo de prueba")); await guardar;
        Assert.Equal("Fallo de prueba",Get<string>(dialogo,"Error")); Assert.Equal(2,Get<HashSet<int>>(dialogo,"Seleccion").Count);
        Assert.NotNull(Get<IReadOnlyList<ProductoElegibilidad>>(dialogo,"Revision"));
    }

    [Fact]
    public async Task Render_AlcanceSeguro_ColorTallaPrecio_ControlesYTextoDeGaleria()
    {
        var servicios = new ServiceCollection(); servicios.AddLogging(); servicios.AddSingleton<Microsoft.JSInterop.IJSRuntime>(new JSNulo()); servicios.AddSingleton<IProductoGestionService>(new GestionFalsa());
        await using var proveedor = servicios.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(proveedor,proveedor.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<ProductoGestionDialogo>(ParameterView.FromDictionary(new Dictionary<string,object?>
        {
            [nameof(ProductoGestionDialogo.Individual)]=Producto(1,"Azul"), [nameof(ProductoGestionDialogo.Inicial)]=AccionProducto.ImagenPrincipal
        }))).ToHtmlString());
        var texto=System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("Solo este producto (predeterminado)",texto); Assert.Contains("Seleccionar miembros del grupo",texto);
        Assert.Contains("Color: Azul",texto); Assert.Contains("Talla: M",texto); Assert.Contains("Q",texto);
        Assert.Contains("fotografías secundarias",texto); Assert.Contains("no determina la selección",texto);
        Assert.Contains("overflow-y-auto",html); Assert.Contains("max-h-",html);
    }

    private sealed class GestionFalsa : IProductoGestionService
    {
        private readonly ProductoDto[] miembros=[Producto(1,"Azul"),Producto(2,"Azul"),Producto(3,"Rojo")];
        public int[]? Revisados; public IReadOnlyList<ProductoSeleccion>? Aplicados; public int Solicitudes;
        public TaskCompletionSource<ServiceResult<ProductoGestionResultado>>? Pendiente;
        public Task<ServiceResult<IReadOnlyList<ProductoDto>>> AlcanceAsync(int id,CancellationToken ct=default)=>Task.FromResult(ServiceResult<IReadOnlyList<ProductoDto>>.Ok(miembros));
        public Task<ServiceResult<IReadOnlyList<ProductoElegibilidad>>> RevisarAsync(IReadOnlyList<int> ids,AccionProducto a,CancellationToken ct=default)
        {
            Revisados=ids.ToArray(); return Task.FromResult(ServiceResult<IReadOnlyList<ProductoElegibilidad>>.Ok(ids.Select(id=>new ProductoElegibilidad(miembros.FirstOrDefault(x=>x.Id==id)??Producto(id,"Rojo"),true,"Elegible")).ToArray()));
        }
        public Task<ServiceResult<ProductoGestionResultado>> AplicarAsync(IReadOnlyList<ProductoSeleccion> s,AccionProducto a,decimal? p,Stream? imagen,string clave,CancellationToken ct=default)
        {
            Solicitudes++; Aplicados=s; return Pendiente?.Task??Task.FromResult(ServiceResult<ProductoGestionResultado>.Ok(new(s.Select(x=>x.Id).ToArray(),a)));
        }
    }
    private sealed class JSNulo : Microsoft.JSInterop.IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string id,object?[]? args)=>ValueTask.FromResult(default(T)!);
        public ValueTask<T> InvokeAsync<T>(string id,CancellationToken ct,object?[]? args)=>ValueTask.FromResult(default(T)!);
    }
}
