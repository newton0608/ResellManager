using Microsoft.AspNetCore.Antiforgery;
using ResellManager.Application.Interfaces;

namespace ResellManager.Web.Finanzas;

public static class EtiquetasB1Endpoints
{
    public static IEndpointRouteBuilder MapEtiquetasB1(this IEndpointRouteBuilder app)
    {
        app.MapGet("/etiquetas/{id:guid}/b1/directa",async(Guid id,decimal? x,decimal? y,IEtiquetasService servicio,HttpContext contexto,CancellationToken ct)=>
        {
            contexto.Response.Headers.CacheControl="no-store";
            var r=await servicio.PrepararB1Async(id,x??0,y??0,ct);
            return r.IsSuccess ? Results.Ok(r.Value) : Results.BadRequest(new{error=r.ErrorMessage});
        }).RequireAuthorization();
        app.MapPost("/etiquetas/{id:guid}/b1/intento",Reclamar).RequireAuthorization();
        return app;
    }
    private static async Task<IResult> Reclamar(Guid id,AjustesB1 ajustes,IEtiquetasService servicio,
        HttpContext contexto,IAntiforgery antiforgery,CancellationToken ct)
    {
        contexto.Response.Headers.CacheControl="no-store";
        try{await antiforgery.ValidateRequestAsync(contexto);}
        catch(AntiforgeryValidationException){return Results.BadRequest(new{error="Recarga la página antes de imprimir."});}
        var r=await servicio.ReclamarImpresionB1Async(id,ajustes,ct);
        return r.IsSuccess ? Results.Ok(new{registrado=true}) : Results.Conflict(new{error=r.ErrorMessage});
    }
}
