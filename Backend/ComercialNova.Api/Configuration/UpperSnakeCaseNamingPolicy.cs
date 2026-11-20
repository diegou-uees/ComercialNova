using System.Text;
using System.Text.Json;

namespace ComercialNova.Api.Configuration;

/// <summary>Serializa enums como EFECTIVO, RESERVA_VENCIDA, etc., igual que los codigos de la base de datos.</summary>
public sealed class UpperSnakeCaseNamingPolicy : JsonNamingPolicy
{
    public override string ConvertName(string name)
    {
        var sb = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]))
            {
                sb.Append('_');
            }

            sb.Append(char.ToUpperInvariant(name[i]));
        }

        return sb.ToString();
    }
}
