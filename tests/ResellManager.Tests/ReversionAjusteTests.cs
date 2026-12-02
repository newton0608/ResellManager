using System.Reflection;
using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Infrastructure.Services;
using ResellManager.Web.Components.Finanzas;
using ResellManager.Web.Components.Pages;
using static ResellManager.Tests.RevisionOperacionesTests;

namespace ResellManager.Tests;

public sealed class ReversionAjusteTests
{
    [Fact]
    public async Task Dialogo_RenderizaOriginalEImporteInversoFijoConMotivoRequerido()
    {
        await using var t = await TestDatabase.CreateAsync();
        var servicio = new FinanzasService(t.Db, new FinanzasTests.Acceso(false), TimeProvider.System);
        var original = new MovimientoDto(Guid.NewGuid().ToString(), t.Cliente.Id, "Cliente sintético", "Ajuste", new(2026,12,2), null, 100, null, "Motivo original", "", null);
        await using var servicios = new ServiceCollection().AddLogging().AddSingleton<IFinanzasService>(servicio)
            .AddSingleton<IJSRuntime>(new JsNoInvocado()).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(servicios, servicios.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () => WebUtility.HtmlDecode(
            (await renderer.RenderComponentAsync<ReversionAjusteDialogo>(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Original"] = original }))).ToHtmlString()));
        Assert.Contains("<dialog", html);
        Assert.Contains("aria-labelledby", html);
        Assert.Contains(original.Id, html);
        Assert.Contains(original.Cliente, html);
        Assert.Contains(original.Descripcion, html);
        Assert.Contains($"Importe inverso fijo: <strong>Q {(-100m).ToString("N2")}</strong>", html);
        Assert.Contains("required", html);
        Assert.DoesNotContain("type=\"number\"", html);
        Assert.DoesNotContain(".ToString", html);
        Assert.Contains("Revisar reversión", html);
        Assert.Contains("Cancelar", html);
    }

    [Fact]
    public async Task Dialogo_MotivoRevisionYCancelarNoEscriben_ConfirmarConservaOriginal()
    {
        await using var t = await TestDatabase.CreateAsync();
        var servicio = new FinanzasService(t.Db, new FinanzasTests.Acceso(false), TimeProvider.System);
        var ajuste = await servicio.AjustarAsync(new(t.Cliente.Id, 100, "Original sintético", "original"));
        var original = Assert.Single((await servicio.ConsultarAsync(new(t.Cliente.Id))).Value!.Filas);
        var dialogo = Crear(servicio, original);
        await CallAsync(dialogo, "Continuar");
        Assert.Equal("Introduce un motivo.", Get<string>(dialogo, "Error"));
        Assert.Null(Get<ResultadoAjusteDto?>(dialogo, "Revision"));
        Set(dialogo, "Motivo", "Corrección sintética");
        await CallAsync(dialogo, "Continuar");
        var revision = Get<ResultadoAjusteDto>(dialogo, "Revision");
        Assert.Equal((100m, -100m, 0m), (revision.SaldoAnterior, revision.Cambio, revision.SaldoResultante));
        Assert.Single(await t.Db.MovimientosCuenta.ToListAsync());
        var cancelado = false;
        Set(dialogo, "Cancelar", EventCallback.Factory.Create(new object(), () => cancelado = true));
        await dialogo.Cancelar.InvokeAsync();
        Assert.True(cancelado);
        Assert.Single(await t.Db.MovimientosCuenta.ToListAsync());
        dialogo = Crear(servicio, original);
        Set(dialogo, "Motivo", "Corrección sintética");
        await CallAsync(dialogo, "Continuar");
        ResultadoAjusteDto? guardado = null;
        Set(dialogo, "Guardado", EventCallback.Factory.Create<ResultadoAjusteDto>(new object(), r => guardado = r));
        await CallAsync(dialogo, "Continuar");
        Assert.NotNull(guardado);
        Assert.Equal(0, guardado.SaldoResultante);
        var historial = (await servicio.ConsultarAsync(new(t.Cliente.Id))).Value!;
        Assert.Equal(2, historial.Filas.Count);
        Assert.Contains(historial.Filas, x => Guid.TryParse(x.Id, out var id) && id == ajuste.Value!.MovimientoId && x.Importe == 100 && x.Revertido);
        Assert.Contains(historial.Filas, x => x.OriginalId == original.Id && x.Importe == -100);
    }

    [Fact]
    public async Task Dialogo_ErrorDeSaldoAlConfirmar_ConservaRevisionYNoAnunciaExito()
    {
        await using var t = await TestDatabase.CreateAsync();
        var servicio = new FinanzasService(t.Db, new FinanzasTests.Acceso(false), TimeProvider.System);
        await servicio.AjustarAsync(new(t.Cliente.Id,100,"Original","original"));
        var original = Assert.Single((await servicio.ConsultarAsync(new(t.Cliente.Id))).Value!.Filas);
        var dialogo = Crear(servicio, original);
        Set(dialogo, "Motivo", "Revertir");
        await CallAsync(dialogo, "Continuar");
        await servicio.AjustarAsync(new(t.Cliente.Id,-50,"Cambio concurrente","concurrente"));
        var exito = false;
        Set(dialogo, "Guardado", EventCallback.Factory.Create<ResultadoAjusteDto>(new object(), _ => exito = true));
        await CallAsync(dialogo, "Continuar");
        Assert.Contains("saldo a favor", Get<string>(dialogo, "Error"));
        Assert.NotNull(Get<ResultadoAjusteDto>(dialogo, "Revision"));
        Assert.Equal("Revertir", Get<string>(dialogo, "Motivo"));
        Assert.False(exito);
        Assert.Equal(2, await t.Db.MovimientosCuenta.CountAsync());
    }

    [Fact]
    public async Task Dialogo_DobleEnvioYResultadoIncierto_ReintentaMismaClaveYContenido()
    {
        var proxy = DispatchProxy.Create<IFinanzasService, ServicioProxy>();
        var control = (ServicioProxy)(object)proxy;
        var respuesta = new TaskCompletionSource<ServiceResult<ResultadoAjusteDto>>();
        var intentos = new List<object?[]>();
        control.Ejecutar = (metodo, args) =>
        {
            if (metodo.Name == nameof(IFinanzasService.RevisarAjusteAsync))
                return Task.FromResult(ServiceResult<ResultadoAjusteDto>.Ok(new(Guid.Empty,100,-100,0)));
            intentos.Add(args.ToArray());
            return intentos.Count == 1 ? respuesta.Task : Task.FromResult(ServiceResult<ResultadoAjusteDto>.Ok(new(Guid.NewGuid(),100,-100,0)));
        };
        var dialogo = Crear(proxy, new(Guid.NewGuid().ToString(),1,"Cliente sintético","Ajuste",new(2026,12,2),null,100,null,"Original","",null));
        Set(dialogo, "Motivo", "Motivo fijo");
        await CallAsync(dialogo, "Continuar");
        var primera = CallAsync(dialogo, "Continuar");
        await CallAsync(dialogo, "Continuar");
        Assert.Single(intentos);
        respuesta.SetException(new IOException("Resultado incierto sintético"));
        await primera;
        Assert.Contains("reintenta con la misma operación", Get<string>(dialogo, "Error"));
        await CallAsync(dialogo, "Continuar");
        Assert.Equal(2, intentos.Count);
        Assert.Equal(intentos[0], intentos[1]);
    }

    [Fact]
    public async Task Pagina_AbrirCancelarYGuardarConservanBorradorFiltrosYPagina()
    {
        var pagina = new Movimientos();
        var original = new MovimientoDto(Guid.NewGuid().ToString(),1,"Sintético","Ajuste",new(2026,12,2),null,10,null,"Motivo","REF",null);
        var filtro = new FiltroMovimientos(1, Tipo:"Ajuste", Referencia:"REF");
        void Campo(string nombre, object valor) => typeof(Movimientos).GetField(nombre, Flags)!.SetValue(pagina, valor);
        object? Leer(string nombre) => typeof(Movimientos).GetField(nombre, Flags)!.GetValue(pagina);
        Campo("Aplicado", filtro); Campo("NumeroPagina", 3); Campo("Importe", 12m); Campo("Motivo", "Borrador");
        var clave = Leer("Clave");
        Call(pagina, "ElegirReversion", original);
        Assert.Same(original, Leer("Reversion"));
        Call(pagina, "CerrarReversion");
        Assert.Null(Leer("Reversion"));
        var proxy = DispatchProxy.Create<IFinanzasService, ServicioProxy>();
        ((ServicioProxy)(object)proxy).Ejecutar = (_, args) =>
        {
            Assert.Equal(filtro with { Pagina = 3 }, args[0]);
            return Task.FromResult(ServiceResult<PaginaMovimientosDto>.Ok(new([original with { Revertido = true }],3,false,0)));
        };
        Set(pagina, "Finanzas", proxy);
        Call(pagina, "ElegirReversion", original);
        await CallAsync(pagina, "ReversionGuardada", new ResultadoAjusteDto(Guid.NewGuid(),10,-10,0));
        Assert.Same(filtro, Leer("Aplicado"));
        Assert.Equal(3, Leer("NumeroPagina"));
        Assert.Equal(12m, Leer("Importe"));
        Assert.Equal("Borrador", Leer("Motivo"));
        Assert.Equal(clave, Leer("Clave"));
        Assert.Contains("Reversión aplicada", (string)Leer("Exito")!);
        Call(pagina, "ElegirReversion", original);
        Assert.Null(Leer("Reversion"));
    }

    private static ReversionAjusteDialogo Crear(IFinanzasService servicio, MovimientoDto original)
    {
        var dialogo = new ReversionAjusteDialogo();
        Set(dialogo, "Finanzas", servicio); Set(dialogo, "Original", original);
        return dialogo;
    }
    public class ServicioProxy : DispatchProxy
    {
        public Func<MethodInfo, object?[], object?> Ejecutar { get; set; } = null!;
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Ejecutar(targetMethod!, args!);
    }
    private sealed class JsNoInvocado : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new NotSupportedException();
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken ct, object?[]? args) => throw new NotSupportedException();
    }
}
