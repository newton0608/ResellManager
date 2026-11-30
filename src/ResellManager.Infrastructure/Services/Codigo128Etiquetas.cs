using ResellManager.Application.Interfaces;
namespace ResellManager.Infrastructure.Services;

// Symbol widths verified against the Quagga2 decoder already distributed with this application.
/*
The MIT License (MIT)

Copyright (c) 2014 Christoph Oberhofer, (c) 2019 Eric Blade and all other contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

*/
internal static class Codigo128Etiquetas
{
    private static readonly string[] Patrones = [
        "212222",
        "222122",
        "222221",
        "121223",
        "121322",
        "131222",
        "122213",
        "122312",
        "132212",
        "221213",
        "221312",
        "231212",
        "112232",
        "122132",
        "122231",
        "113222",
        "123122",
        "123221",
        "223211",
        "221132",
        "221231",
        "213212",
        "223112",
        "312131",
        "311222",
        "321122",
        "321221",
        "312212",
        "322112",
        "322211",
        "212123",
        "212321",
        "232121",
        "111323",
        "131123",
        "131321",
        "112313",
        "132113",
        "132311",
        "211313",
        "231113",
        "231311",
        "112133",
        "112331",
        "132131",
        "113123",
        "113321",
        "133121",
        "313121",
        "211331",
        "231131",
        "213113",
        "213311",
        "213131",
        "311123",
        "311321",
        "331121",
        "312113",
        "312311",
        "332111",
        "314111",
        "221411",
        "431111",
        "111224",
        "111422",
        "121124",
        "121421",
        "141122",
        "141221",
        "112214",
        "112412",
        "122114",
        "122411",
        "142112",
        "142211",
        "241211",
        "221114",
        "413111",
        "241112",
        "134111",
        "111242",
        "121142",
        "121241",
        "114212",
        "124112",
        "124211",
        "411212",
        "421112",
        "421211",
        "212141",
        "214121",
        "412121",
        "111143",
        "111341",
        "131141",
        "114113",
        "114311",
        "411113",
        "411311",
        "113141",
        "114131",
        "311141",
        "411131",
        "211412",
        "211214",
        "211232",
        "2331112"];
    internal static IReadOnlyList<int> Simbolos(string codigo)
    {
        if(codigo.Length is <1 or >100 || codigo.Any(c=>c<' '||c>'~'))
            throw new ArgumentException("El código no puede codificarse con Code 128.");
        var datos=new List<int>{104}; // Start B: el prefijo PRO- conserva sus cuatro caracteres.
        if(codigo.StartsWith("PRO-",StringComparison.Ordinal) && codigo.Length>=10 && codigo[4..].All(c=>c is >= '0' and <= '9'))
        {
            var prefijo=4+(codigo.Length-4)%2;
            foreach(var c in codigo[..prefijo])datos.Add(c-32);
            datos.Add(99); // Switch C: pares numéricos, sin cambiar el contenido del identificador.
            for(var i=prefijo;i<codigo.Length;i+=2)datos.Add((codigo[i]-'0')*10+codigo[i+1]-'0');
        }
        else foreach(var c in codigo)datos.Add(c-32); // Los códigos históricos siguen utilizando B.
        var suma=datos[0];
        for(var i=1;i<datos.Count;i++)suma+=datos[i]*i;
        datos.Add(suma%103);datos.Add(106);return datos;
    }
    internal static int[] Anchuras(string codigo)=>Simbolos(codigo).SelectMany(s=>Patrones[s].Select(c=>c-'0')).ToArray();
    internal static decimal AnchoMinimo(string codigo,PerfilEtiquetas perfil)=>(Anchuras(codigo).Sum()+20)*2*25.4m/perfil.Dpi+2*perfil.MargenMm;
}
