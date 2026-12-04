using Microsoft.EntityFrameworkCore;
using ResellManager.Application.DTOs;
using ResellManager.Infrastructure.Services;
using ResellManager.Web.Components.Pages;
using static ResellManager.Tests.RevisionOperacionesTests;

namespace ResellManager.Tests;

public sealed class AperturaCarteraUiTests
{
    private static void Campo(object pagina, string nombre, object? valor) =>
        pagina.GetType().GetField(nombre, Flags)!.SetValue(pagina, valor);

    private static T Valor<T>(object pagina, string nombre) =>
        (T)pagina.GetType().GetField(nombre, Flags)!.GetValue(pagina)!;

    private static AperturaCarteraPagina Crear(TestDatabase test)
    {
        var pagina = new AperturaCarteraPagina();
        Set(pagina, "Finanzas", new FinanzasService(test.Db, new FinanzasTests.Acceso(false), TimeProvider.System));
        return pagina;
    }

    [Fact]
    public async Task Existente_EnviaIdentidadRealSinCapturaManual_YReiniciaSoloCaptura()
    {
        await using var test = await TestDatabase.CreateAsync();
        test.Cliente.Apellidos = "Apellido sintético";
        await test.Db.SaveChangesAsync();
        var cliente = (await new ClienteService(test.Db).ObtenerPorIdAsync(test.Cliente.Id)).Value!;
        var pagina = Crear(test);
        // Valores manuales anteriores nunca deben sustituir la identidad seleccionada.
        Campo(pagina, "Nombre", "Nombre ajeno");
        Campo(pagina, "Apellido", "Apellido ajeno");
        Campo(pagina, "Telefono", "00000000");
        Campo(pagina, "Deuda", 1250m);
        Campo(pagina, "Observacion", "Deuda sintética");
        Call(pagina, "SeleccionarCliente", cliente);
        await CallAsync(pagina, "Agregar");

        var vista = Valor<AperturaDto>(pagina, "Vista");
        Assert.True(vista.PuedeConfirmar);
        Assert.Equal(new FilaAperturaInput(cliente.Id, cliente.Telefono, cliente.Nombres, cliente.Apellidos, 1250m, "Deuda sintética"), Assert.Single(vista.Entradas!));
        Assert.Null(Valor<ClienteDto?>(pagina, "ClienteSeleccionado"));
        Assert.Equal(0m, Valor<decimal>(pagina, "Deuda"));
        Assert.Equal("", Valor<string>(pagina, "Observacion"));
        await CallAsync(pagina, "Agregar"); // Sin selección no agrega una fila vacía.
        Assert.Single(Valor<List<FilaAperturaInput>>(pagina, "Filas"));
        Assert.Empty(await test.Db.MovimientosCuenta.ToListAsync());
        Assert.Single(await test.Db.Clientes.ToListAsync());
    }

    [Fact]
    public async Task LimpiarCambiarSeleccionYModo_ConservaDeudaObservacionYBorrador()
    {
        await using var test = await TestDatabase.CreateAsync();
        var clientes = new ClienteService(test.Db);
        var cliente = (await clientes.ObtenerPorIdAsync(test.Cliente.Id)).Value!;
        var otro = (await clientes.CrearAsync(new("Beatriz sintética", "QA", "55550002", null, null))).Value!;
        var pagina = Crear(test);
        Campo(pagina, "Deuda", 10m);
        Call(pagina, "SeleccionarCliente", cliente);
        await CallAsync(pagina, "Agregar");
        Campo(pagina, "Deuda", 20m);
        Campo(pagina, "Observacion", "Conservar al cambiar");
        Call(pagina, "SeleccionarCliente", cliente);
        var version = Valor<int>(pagina, "VersionBuscador");
        Call(pagina, "LimpiarSeleccion");
        Assert.Null(Valor<ClienteDto?>(pagina, "ClienteSeleccionado"));
        Assert.True(Valor<int>(pagina, "VersionBuscador") > version);
        Call(pagina, "SeleccionarCliente", otro);
        Assert.Equal(20m, Valor<decimal>(pagina, "Deuda"));
        Assert.Equal("Conservar al cambiar", Valor<string>(pagina, "Observacion"));
        await CallAsync(pagina, "Agregar");
        Assert.Equal(new int?[] { cliente.Id, otro.Id }, Valor<AperturaDto>(pagina, "Vista").Entradas!.Select(f => f.ClienteId));

        Call(pagina, "SeleccionarCliente", cliente);
        Call(pagina, "CambiarModo", true);
        Assert.Null(Valor<ClienteDto?>(pagina, "ClienteSeleccionado"));
        Campo(pagina, "Nombre", "Descartar captura");
        Call(pagina, "LimpiarCaptura");
        Assert.False(Valor<bool>(pagina, "ClienteNuevo"));
        Assert.Equal("", Valor<string>(pagina, "Nombre"));
        Assert.Equal(2, Valor<List<FilaAperturaInput>>(pagina, "Filas").Count);
        Assert.Equal(30m, (await new FinanzasService(test.Db, new FinanzasTests.Acceso(false), TimeProvider.System).AperturaAsync()).Value!.Total);
    }

    [Fact]
    public async Task Nuevo_CapturaManualYRecarga_ConservanBorradorCsvSinCrearCliente()
    {
        await using var test = await TestDatabase.CreateAsync();
        var finanzas = new FinanzasService(test.Db, new FinanzasTests.Acceso(false), TimeProvider.System);
        var csv = await finanzas.PrepararCsvAsync("clienteId,telefono,nombre,apellido,deuda,observacion\n,55550003,CSV,QA,5.00,Anterior");
        Assert.True(csv.IsSuccess);
        var pagina = Crear(test);
        await CallAsync(pagina, "OnInitializedAsync");
        Call(pagina, "SeleccionarCliente", (await new ClienteService(test.Db).ObtenerPorIdAsync(test.Cliente.Id)).Value!);
        Call(pagina, "CambiarModo", true);
        Campo(pagina, "Nombre", "Clara");
        Campo(pagina, "Apellido", "Sintética");
        Campo(pagina, "Telefono", "55550004");
        Campo(pagina, "Deuda", 25m);
        await CallAsync(pagina, "Agregar");

        var recarga = Crear(test);
        await CallAsync(recarga, "OnInitializedAsync");
        var filas = Valor<List<FilaAperturaInput>>(recarga, "Filas");
        Assert.Equal(csv.Value!.Entradas![0], filas[0]);
        Assert.Equal(new FilaAperturaInput(null, "55550004", "Clara", "Sintética", 25m, ""), filas[1]);
        Assert.True(Valor<AperturaDto>(recarga, "Vista").PuedeConfirmar);
        Assert.Single(await test.Db.Clientes.ToListAsync());
        Assert.Empty(await test.Db.MovimientosCuenta.ToListAsync());
    }
}
