using SkiaSharp;

namespace ResellManager.Infrastructure.Services;

// Skia sin fontconfig puede devolver una fuente vacía aunque el sistema tenga fuentes instaladas.
// Recursos compartidos e inmutables: las medidas y los glifos son iguales en Linux y Windows.
internal static class FuentesEtiquetas
{
    private static readonly Lazy<SKTypeface> Regular = new(()=>Leer("DejaVuSans.ttf"));
    private static readonly Lazy<SKTypeface> Bold = new(()=>Leer("DejaVuSans-Bold.ttf"));
    internal static SKTypeface Obtener(bool negrita)=>negrita?Bold.Value:Regular.Value;
    private static SKTypeface Leer(string nombre)
    {
        using var stream=typeof(FuentesEtiquetas).Assembly.GetManifestResourceStream("ResellManager.Infrastructure.Resources.Etiquetas."+nombre)
            ?? throw new InvalidOperationException("No se encontró la fuente incluida para las etiquetas.");
        using var datos=SKData.Create(stream);
        return SKTypeface.FromData(datos) ?? throw new InvalidOperationException("La fuente de etiquetas no es válida.");
    }
}
