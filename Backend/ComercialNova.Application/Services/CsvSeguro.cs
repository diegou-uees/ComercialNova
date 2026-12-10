using System.Globalization;
using System.Text;

namespace ComercialNova.Application.Services;

/// <summary>
/// Arma archivos CSV separados por punto y coma, en UTF-8 con BOM (para Excel). Cada celda va entre comillas y
/// las que empiezan con = + - @ o un salto se prefijan con apóstrofo para evitar inyección de fórmulas.
/// </summary>
internal static class CsvSeguro
{
    public static byte[] Armar<T>(string encabezado, IEnumerable<T> filas, Func<T, object?[]> celdas)
    {
        var csv = new StringBuilder(encabezado).Append("\r\n");
        foreach (var fila in filas)
            csv.AppendLine(string.Join(";", celdas(fila).Select(Celda)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }

    private static string Celda(object? valor)
    {
        var s = Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "";
        var inicio = s.TrimStart();
        if (inicio.StartsWith('=') || inicio.StartsWith('+') || inicio.StartsWith('-') || inicio.StartsWith('@')
            || s.StartsWith('\t') || s.StartsWith('\r') || s.StartsWith('\n'))
            s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
