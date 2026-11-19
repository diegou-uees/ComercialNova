namespace ComercialNova.Infrastructure.Data;

internal static class SqlTexto
{
    /// <summary>Patron para ILIKE que trata %, _ y \ del usuario como literales.</summary>
    public static string? PatronContiene(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        var escapado = texto.Trim()
            .Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
        return $"%{escapado}%";
    }

    /// <summary>Npgsql exige offset 0 para timestamptz.</summary>
    public static DateTimeOffset? Utc(DateTimeOffset? valor) => valor?.ToUniversalTime();
}
