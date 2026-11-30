using System.Globalization;
using System.Xml.Linq;
using System.Xml;
using ResellManager.Application.Common;
using ResellManager.Application.Interfaces;
using SkiaSharp;

namespace ResellManager.Infrastructure.Services;

internal sealed record TextoEtiqueta(string Texto, float X, float Y, float Tamano, bool Negrita);
internal sealed record BarraEtiqueta(float X, float Y, float Ancho, float Alto);
internal sealed record DisenoEtiqueta(float Ancho, float Alto, IReadOnlyList<TextoEtiqueta> Textos, IReadOnlyList<BarraEtiqueta> Barras);

// Un mismo plan medido en puntos tipográficos alimenta SVG y PDF. Nunca recorta datos ni comprime barras.
internal static class DisenoEtiquetas
{
    private const float PuntosMm = 72f / 25.4f;
    internal static bool PerfilValido(PerfilEtiquetas p) => p.AnchoMm is >=20 and <=200 && p.AltoMm is >=25 and <=150
        && p.MargenMm is >=1 and <=5 && p.Dpi is 203 or 300 or 600;

    internal static ServiceResult<DisenoEtiqueta> Crear(FilaEtiquetaDto fila, PerfilEtiquetas perfil)
    {
        if (!PerfilValido(perfil)) return ServiceResult<DisenoEtiqueta>.Failure("Perfil inválido: ancho 20–200 mm, alto 25–150 mm, margen 1–5 mm y 203/300/600 dpi.");
        if (string.IsNullOrWhiteSpace(fila.Nombre) || fila.Nombre.Length>1000 || fila.Atributos.Length>5000)
            return ServiceResult<DisenoEtiqueta>.Failure("Nombre o atributos fuera del tamaño admitido.");
        try { XmlConvert.VerifyXmlChars(fila.Nombre);XmlConvert.VerifyXmlChars(fila.Atributos); }
        catch(XmlException) { return ServiceResult<DisenoEtiqueta>.Failure("El texto contiene caracteres no imprimibles."); }
        int[] patron;
        try { patron = Codigo128Etiquetas.Anchuras(fila.Codigo); }
        catch (ArgumentException e) { return ServiceResult<DisenoEtiqueta>.Failure(e.Message); }
        var ancho=(float)perfil.AnchoMm*PuntosMm; var alto=(float)perfil.AltoMm*PuntosMm;
        var punto=72f/perfil.Dpi; var modulo=2*punto;
        var margen=MathF.Ceiling((float)perfil.MargenMm*PuntosMm/punto)*punto;
        var barrasAncho=patron.Sum()*modulo;
        var minimo=2*margen+20*modulo+barrasAncho;
        if (ancho+0.001f<minimo)
            return ServiceResult<DisenoEtiqueta>.Failure($"El código requiere al menos {MathF.Ceiling(minimo/PuntosMm)} mm de ancho a {perfil.Dpi} dpi, con barras de dos puntos y zonas silenciosas.");
        var barrasAlto=MathF.Ceiling(MathF.Max(8*PuntosMm,barrasAncho*0.15f)/punto)*punto;
        var barrasY=MathF.Floor((alto-margen)/punto)*punto-barrasAlto;
        var disponible=barrasY-2-margen;
        var precio=fila.Precio>0 ? "Q"+fila.Precio.ToString("0.00",CultureInfo.InvariantCulture) : "Consultar precio";
        var normal=FuentesEtiquetas.Obtener(false);
        var negrita=FuentesEtiquetas.Obtener(true);
        foreach (var tamano in new[]{8f,7.5f,7f,6.5f,6f})
        {
            var atributoTamano=MathF.Max(6,tamano-1.5f); var precioTamano=MathF.Max(8,tamano+1);
            using var nombreFont=new SKFont(negrita,tamano); using var atributoFont=new SKFont(normal,atributoTamano);
            using var precioFont=new SKFont(negrita,precioTamano);
            var nombre=Envolver(fila.Nombre,nombreFont,ancho-2*margen);
            var atributos=Envolver(fila.Atributos,atributoFont,ancho-2*margen);
            var altura=nombre.Count*tamano*1.25f+atributos.Count*atributoTamano*1.25f+precioTamano*1.25f+2+(atributos.Count>0?2:0);
            if (altura>disponible || precioFont.MeasureText(precio)>ancho-2*margen) continue;
            var textos=new List<TextoEtiqueta>(); var y=margen;
            foreach(var linea in nombre){textos.Add(new(linea,margen,y-nombreFont.Metrics.Ascent,tamano,true));y+=tamano*1.25f;}
            if(atributos.Count>0)y+=1;
            foreach(var linea in atributos){textos.Add(new(linea,margen,y-atributoFont.Metrics.Ascent,atributoTamano,false));y+=atributoTamano*1.25f;}
            y+=1; textos.Add(new(precio,margen,y-precioFont.Metrics.Ascent,precioTamano,true));
            var barras=new List<BarraEtiqueta>();
            var x=margen+10*modulo+MathF.Floor((ancho-minimo)/(2*punto))*punto;
            for(var i=0;i<patron.Length;i++){var w=patron[i]*modulo;if(i%2==0)barras.Add(new(x,barrasY,w,barrasAlto));x+=w;}
            return ServiceResult<DisenoEtiqueta>.Ok(new(ancho,alto,textos,barras));
        }
        return ServiceResult<DisenoEtiqueta>.Failure($"El contenido de «{fila.Nombre}» no cabe en {perfil.AnchoMm} × {perfil.AltoMm} mm con texto legible y barras completas. Usa un perfil mayor o revisa los datos del producto.");
    }

    private static List<string> Envolver(string texto, SKFont font, float ancho)
    {
        var resultado=new List<string>();
        foreach(var parrafo in texto.Replace("\r","").Split('\n',StringSplitOptions.RemoveEmptyEntries))
        {
            var linea="";
            foreach(var palabra in parrafo.Split(' ',StringSplitOptions.RemoveEmptyEntries))
            {
                if(font.MeasureText(linea.Length==0?palabra:linea+" "+palabra)<=ancho){linea=linea.Length==0?palabra:linea+" "+palabra;continue;}
                if(linea.Length>0){resultado.Add(linea);linea="";}
                var elementos=StringInfo.GetTextElementEnumerator(palabra);
                while(elementos.MoveNext())
                {
                    var letra=elementos.GetTextElement();
                    if(linea.Length>0&&font.MeasureText(linea+letra)>ancho){resultado.Add(linea);linea="";}
                    linea+=letra;
                }
            }
            if(linea.Length>0)resultado.Add(linea);
        }
        return resultado;
    }

    internal static void Dibujar(SKCanvas canvas, DisenoEtiqueta plan)
    {
        canvas.Clear(SKColors.White);
        using var pintura=new SKPaint{Color=SKColors.Black,IsAntialias=true};
        foreach(var t in plan.Textos)
        {
            using var fuente=new SKFont(FuentesEtiquetas.Obtener(t.Negrita),t.Tamano);
            canvas.DrawText(t.Texto,t.X,t.Y,SKTextAlign.Left,fuente,pintura);
        }
        pintura.IsAntialias=false;
        foreach(var b in plan.Barras)canvas.DrawRect(b.X,b.Y,b.Ancho,b.Alto,pintura);
    }

    internal static string Svg(DisenoEtiqueta plan, PerfilEtiquetas perfil)
    {
        XNamespace ns="http://www.w3.org/2000/svg";
        var svg=new XElement(ns+"svg",new XAttribute("width",perfil.AnchoMm.ToString(CultureInfo.InvariantCulture)+"mm"),new XAttribute("height",perfil.AltoMm.ToString(CultureInfo.InvariantCulture)+"mm"),
            new XAttribute("viewBox",$"0 0 {F(plan.Ancho)} {F(plan.Alto)}"));
        svg.Add(new XElement(ns+"rect",new XAttribute("width","100%"),new XAttribute("height","100%"),new XAttribute("fill","white")));
        // Contornos de la misma fuente del PDF: no dependen de fuentes instaladas en el navegador.
        foreach(var t in plan.Textos)
        {
            using var fuente=new SKFont(FuentesEtiquetas.Obtener(t.Negrita),t.Tamano);
            using var path=fuente.GetTextPath(t.Texto,new SKPoint(t.X,t.Y));
            svg.Add(new XElement(ns+"path",new XAttribute("d",path.ToSvgPathData()),new XAttribute("fill","black"),new XAttribute("aria-label",t.Texto)));
        }
        var grupo=new XElement(ns+"g",new XAttribute("shape-rendering","crispEdges"),new XAttribute("aria-label","Código de barras Code 128"));
        foreach(var b in plan.Barras)grupo.Add(new XElement(ns+"rect",new XAttribute("x",F(b.X)),new XAttribute("y",F(b.Y)),new XAttribute("width",F(b.Ancho)),new XAttribute("height",F(b.Alto)),new XAttribute("fill","black")));
        svg.Add(grupo);return svg.ToString(SaveOptions.DisableFormatting);
    }
    private static string F(float valor)=>valor.ToString("0.######",CultureInfo.InvariantCulture);
}
