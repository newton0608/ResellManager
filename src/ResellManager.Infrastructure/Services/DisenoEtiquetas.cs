using System.Globalization;
using System.Xml.Linq;
using System.Xml;
using ResellManager.Application.Common;
using ResellManager.Application.Interfaces;
using SkiaSharp;

namespace ResellManager.Infrastructure.Services;

internal sealed record TextoEtiqueta(string Texto, float X, float Y, float Tamano, bool Negrita);
internal sealed record BarraEtiqueta(float X, float Y, float Ancho, float Alto);
internal sealed record ContornoEtiqueta(string Datos, float Grosor);
internal sealed record DisenoEtiqueta(float Ancho, float Alto, IReadOnlyList<TextoEtiqueta> Textos, IReadOnlyList<BarraEtiqueta> Barras,
    IReadOnlyList<ContornoEtiqueta> Logo, BarraEtiqueta Separador);

// Un mismo plan medido en puntos tipográficos alimenta SVG, PDF y B1. La adaptación comercial nunca comprime barras.
internal static class DisenoEtiquetas
{
    private const float PuntosMm = 72f / 25.4f;
    private static readonly Lazy<(string[] Contornos,float Grosor)> Logo = new(() =>
    {
        using var stream=typeof(DisenoEtiquetas).Assembly.GetManifestResourceStream("ResellManager.Infrastructure.Resources.Etiquetas.Virtuosa.svg")
            ?? throw new InvalidOperationException("No se encontró el isotipo de etiquetas.");
        var doc=XDocument.Load(stream);
        return (doc.Descendants(XName.Get("path","http://www.w3.org/2000/svg")).Select(p=>p.Attribute("d")!.Value).ToArray(),
            float.Parse(doc.Root!.Attribute("stroke-width")!.Value,CultureInfo.InvariantCulture));
    });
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
        // El código legible tiene su propia banda: nunca invade barras ni zonas silenciosas.
        const float codigoTamano=6.5f;
        using var codigoFont=new SKFont(FuentesEtiquetas.Obtener(false),codigoTamano);
        var codigoAncho=codigoFont.MeasureText(fila.Codigo);
        if(codigoAncho>ancho-2*margen)
            return ServiceResult<DisenoEtiqueta>.Failure("El código interno no cabe como texto legible. Usa un perfil mayor.");
        var codigoY=alto-margen-codigoFont.Metrics.Descent;
        var barrasY=MathF.Floor((alto-margen-codigoTamano*1.25f-2)/punto)*punto-barrasAlto;
        var separadorY=barrasY-2;
        var disponible=separadorY-2-margen;
        var logoAlto=6.5f*PuntosMm;
        var logoAncho=logoAlto*1050/1240;
        var logoX=ancho-margen-logoAncho;
        var contornos=Logo.Value.Contornos.Select(d=>
        {
            using var path=SKPath.ParseSvgPathData(d);
            path.Transform(SKMatrix.CreateScale(logoAncho/1050,logoAlto/1240));
            path.Transform(SKMatrix.CreateTranslation(logoX-100*logoAncho/1050,margen-20*logoAlto/1240));
            return new ContornoEtiqueta(path.ToSvgPathData(),Logo.Value.Grosor*logoAlto/1240);
        }).ToArray();
        var precio=fila.Precio>0 ? "Q"+fila.Precio.ToString("0.00",CultureInfo.InvariantCulture) : "Consultar precio";
        var normal=FuentesEtiquetas.Obtener(false);
        var negrita=FuentesEtiquetas.Obtener(true);
        // Conserva primero la representación anterior, incluidos los atributos íntegros.
        // Solo si falla, adapta atributos a 6 pt reservando al menos una línea de nombre.
        foreach (var adaptarAtributos in new[]{false,true})
        foreach (var truncarNombre in new[]{false,true})
        foreach (var tamano in truncarNombre || adaptarAtributos ? new[]{6f} : new[]{8f,7.5f,7f,6.5f,6f})
        {
            var atributoTamano=MathF.Max(6,tamano-1.5f); const float precioTamano=10;
            var anchoTexto=logoX-margen-3;
            using var nombreFont=new SKFont(negrita,tamano); using var atributoFont=new SKFont(normal,atributoTamano);
            using var precioFont=new SKFont(negrita,precioTamano);
            var maxAtributos=Math.Max(0,(int)MathF.Floor((disponible-precioTamano-2-tamano*1.15f-1)/(atributoTamano*1.15f)));
            var atributos=adaptarAtributos ? AjustarAtributos(fila.Atributos,atributoFont,anchoTexto,maxAtributos)
                : Envolver(fila.Atributos,atributoFont,anchoTexto);
            var reservado=atributos.Count*atributoTamano*1.15f+precioTamano+2+(atributos.Count>0?1:0);
            var maxLineas=Math.Min(2,(int)MathF.Floor((disponible-reservado)/(tamano*1.15f)));
            if(maxLineas<1 || atributos.Any(a=>atributoFont.MeasureText(a)>anchoTexto)
                || precioFont.MeasureText(precio)>ancho-2*margen) continue;
            var nombre=AjustarNombre(fila.Nombre,nombreFont,anchoTexto,maxLineas,truncarNombre);
            if(nombre is null) continue;
            var textos=new List<TextoEtiqueta>(); var y=margen;
            foreach(var linea in nombre){textos.Add(new(linea,margen,y-nombreFont.Metrics.Ascent,tamano,true));y+=tamano*1.15f;}
            if(atributos.Count>0)y+=1;
            foreach(var linea in atributos){textos.Add(new(linea,margen,y-atributoFont.Metrics.Ascent,atributoTamano,false));y+=atributoTamano*1.15f;}
            // Precio anclado encima de la división; nombre y atributos envuelven a su izquierda.
            textos.Add(new(precio,margen,separadorY-2-precioFont.Metrics.Descent,precioTamano,true));
            textos.Add(new(fila.Codigo,(ancho-codigoAncho)/2,codigoY,codigoTamano,false));
            var barras=new List<BarraEtiqueta>();
            var x=margen+10*modulo+MathF.Floor((ancho-minimo)/(2*punto))*punto;
            for(var i=0;i<patron.Length;i++){var w=patron[i]*modulo;if(i%2==0)barras.Add(new(x,barrasY,w,barrasAlto));x+=w;}
            return ServiceResult<DisenoEtiqueta>.Ok(new(ancho,alto,textos,barras,contornos,new(margen,separadorY,ancho-2*margen,punto)));
        }
        return ServiceResult<DisenoEtiqueta>.Failure($"El contenido de «{fila.Nombre}» no cabe en {perfil.AnchoMm} × {perfil.AltoMm} mm con texto legible y barras completas. Usa un perfil mayor o revisa los datos del producto.");
    }

    private static List<string> AjustarAtributos(string texto, SKFont font, float ancho, int maxLineas)
    {
        if(maxLineas<1 || string.IsNullOrWhiteSpace(texto))return [];
        // El snapshot es texto, también en lotes antiguos. No consulta categorías ni deduce valores.
        // Talla precede a color incluso si este ocupa muchas líneas; aroma precede a secundarios.
        var atributos=texto.Split(" · ",StringSplitOptions.RemoveEmptyEntries).Select((parte,orden)=>
        {
            var corte=parte.IndexOf(": ",StringComparison.Ordinal);
            var clave=corte<0 ? "" : parte[..corte].Trim();
            var valor=corte<0 ? parte : parte[(corte+2)..];
            var prioridad=clave.ToLowerInvariant() switch {"talla"=>0,"color"=>1,"aroma"=>2,_=>3};
            var prefijo=clave.ToLowerInvariant() switch
            {
                "talla"=>"T.","color"=>"Col.","aroma"=>"Aroma", "capacidad"=>"Cap.",
                "peso"=>"Peso","presentación"=>"Pres.",_=>Abreviar(clave,12)
            };
            return (Prefijo:prefijo,Valor:valor,Prioridad:prioridad,Orden:orden);
        }).OrderBy(a=>a.Prioridad).ThenBy(a=>a.Orden).ToArray();
        // Intenta conservar todos los atributos; solo omite los de menor prioridad si ni
        // sus prefijos y un grafema de cada valor caben. Cada recorte/omisión queda señalado.
        for(var cantidad=atributos.Length;cantidad>0;cantidad--)
        {
            var prefijos=atributos.Take(cantidad).Select(a=>a.Prefijo).ToArray();
            List<string> EnvolverValores(string[] valores)=>Envolver(string.Join(" · ",Enumerable.Range(0,cantidad)
                .Select(i=>(prefijos[i].Length>0?prefijos[i]+": ":"")+valores[i]
                    +(valores[i]!=atributos[i].Valor?"…":"")))+(cantidad<atributos.Length?" · …":""),font,ancho);
            var minimos=atributos.Take(cantidad).Select(a=>StringInfo.GetNextTextElement(a.Valor)).ToArray();
            var minimo=EnvolverValores(minimos);
            if(minimo.Count>maxLineas || minimo.Any(l=>font.MeasureText(l)>ancho))continue;
            // Cota por ancho total antes de envolver: evita trabajo cuadrático con valores
            // de miles de grafemas que jamás pueden ocupar la banda comercial disponible.
            var valores=atributos.Take(cantidad).Select(a=>AbreviarAlAncho(a.Valor,font,ancho*maxLineas)).ToArray();
            while(true)
            {
                var lineas=EnvolverValores(valores);
                if(lineas.Count<=maxLineas && lineas.All(l=>font.MeasureText(l)<=ancho))return lineas;
                var mayor=Enumerable.Range(0,cantidad).Where(i=>StringInfo.ParseCombiningCharacters(valores[i]).Length>1)
                    .OrderByDescending(i=>font.MeasureText(valores[i])).FirstOrDefault(-1);
                if(mayor<0)break;
                var elementos=StringInfo.ParseCombiningCharacters(valores[mayor]);
                var quitar=Math.Max(1,elementos.Length/8);
                valores[mayor]=valores[mayor][..elementos[elementos.Length-quitar]];
            }
        }
        return font.MeasureText("…")<=ancho ? ["…"] : [];
    }

    private static string AbreviarAlAncho(string texto,SKFont font,float ancho)
    {
        if(font.MeasureText(texto)<=ancho)return texto;
        var elementos=StringInfo.ParseCombiningCharacters(texto);
        var minimo=1;var maximo=elementos.Length;
        while(minimo<maximo)
        {
            var medio=(minimo+maximo+1)/2;
            var fin=medio<elementos.Length?elementos[medio]:texto.Length;
            if(font.MeasureText(texto[..fin])<=ancho)minimo=medio;else maximo=medio-1;
        }
        return minimo<elementos.Length?texto[..elementos[minimo]]:texto;
    }

    private static string Abreviar(string texto,int maxGrafemas)
    {
        var elementos=StringInfo.ParseCombiningCharacters(texto);
        return elementos.Length>maxGrafemas ? texto[..elementos[maxGrafemas]]+"…" : texto;
    }

    private static List<string>? AjustarNombre(string texto, SKFont font, float ancho, int maxLineas, bool truncar)
    {
        var lineas=Envolver(texto,font,ancho);
        var desbordada=lineas.FindIndex(l=>font.MeasureText(l)>ancho);
        if(lineas.Count<=maxLineas && desbordada<0) return lineas;
        if(!truncar) return null;
        var cantidad=desbordada>=0 ? Math.Min(maxLineas,desbordada+1) : maxLineas;
        var resultado=lineas.Take(cantidad).ToList();
        var ultima=resultado[^1].TrimEnd();
        // Recorta por grafemas: no separa pares sustitutos, acentos combinados ni secuencias Unicode.
        var original=ultima;
        var elementos=StringInfo.ParseCombiningCharacters(original);
        var longitud=elementos.Length;
        while(font.MeasureText(ultima+"…")>ancho && longitud>0)
            ultima=original[..elementos[--longitud]].TrimEnd();
        resultado[^1]=ultima+"…";
        return resultado;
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
        pintura.Style=SKPaintStyle.Stroke;
        pintura.StrokeCap=SKStrokeCap.Round;pintura.StrokeJoin=SKStrokeJoin.Round;
        foreach(var c in plan.Logo)
        {
            using var path=SKPath.ParseSvgPathData(c.Datos);pintura.StrokeWidth=c.Grosor;canvas.DrawPath(path,pintura);
        }
        pintura.Style=SKPaintStyle.Fill;
        var division=plan.Separador;canvas.DrawRect(division.X,division.Y,division.Ancho,division.Alto,pintura);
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
        var logo=new XElement(ns+"g",new XAttribute("aria-label","Virtuosa Store"),new XAttribute("fill","none"),new XAttribute("stroke","black"),
            new XAttribute("stroke-linecap","round"),new XAttribute("stroke-linejoin","round"));
        foreach(var c in plan.Logo)logo.Add(new XElement(ns+"path",new XAttribute("d",c.Datos),new XAttribute("stroke-width",F(c.Grosor))));
        svg.Add(logo);
        var division=plan.Separador;
        svg.Add(new XElement(ns+"rect",new XAttribute("x",F(division.X)),new XAttribute("y",F(division.Y)),new XAttribute("width",F(division.Ancho)),new XAttribute("height",F(division.Alto)),new XAttribute("fill","black"),new XAttribute("aria-label","División")));
        var grupo=new XElement(ns+"g",new XAttribute("shape-rendering","crispEdges"),new XAttribute("aria-label","Código de barras Code 128"));
        foreach(var b in plan.Barras)grupo.Add(new XElement(ns+"rect",new XAttribute("x",F(b.X)),new XAttribute("y",F(b.Y)),new XAttribute("width",F(b.Ancho)),new XAttribute("height",F(b.Alto)),new XAttribute("fill","black")));
        svg.Add(grupo);return svg.ToString(SaveOptions.DisableFormatting);
    }
    private static string F(float valor)=>valor.ToString("0.######",CultureInfo.InvariantCulture);
}
