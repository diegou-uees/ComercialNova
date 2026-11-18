using System.ComponentModel.DataAnnotations;

namespace ComercialNova.Application.DTOs.Comunes;

/// <summary>Parametros de paginacion comunes a los listados.</summary>
public class PaginacionQuery
{
    public const int TamanoMaximo = 100;

    /// <summary>Numero de pagina, desde 1.</summary>
    [Range(1, 100_000)]
    public int Pagina { get; set; } = 1;

    /// <summary>Registros por pagina (1 a 100).</summary>
    [Range(1, TamanoMaximo)]
    public int TamanoPagina { get; set; } = 20;

    public int Desplazamiento => (Pagina - 1) * TamanoPagina;
}

/// <summary>Resultado paginado.</summary>
public sealed class ResultadoPaginado<T>
{
    public ResultadoPaginado(IReadOnlyList<T> items, int pagina, int tamanoPagina, long totalRegistros)
    {
        Items = items;
        Pagina = pagina;
        TamanoPagina = tamanoPagina;
        TotalRegistros = totalRegistros;
    }

    public IReadOnlyList<T> Items { get; }
    public int Pagina { get; }
    public int TamanoPagina { get; }
    public long TotalRegistros { get; }
    public int TotalPaginas => TamanoPagina <= 0 ? 0 : (int)Math.Ceiling(TotalRegistros / (double)TamanoPagina);
}
