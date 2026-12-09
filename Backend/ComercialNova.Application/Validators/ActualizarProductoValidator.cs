using ComercialNova.Application.DTOs.Catalogo;

namespace ComercialNova.Application.Validators;

/// <summary>Reglas de forma para editar un producto. Los limites coinciden con las columnas de <c>nova.producto</c>.</summary>
public sealed class ActualizarProductoValidator : IValidador<ActualizarProductoRequest>
{
    public const int NombreMaximo = 200;
    public const int DescripcionMaxima = 2000;

    /// <summary><c>numeric(14,2)</c> admite hasta 12 digitos enteros.</summary>
    public const decimal PrecioMaximo = 999_999_999_999.99m;

    public ResultadoValidacion Validar(ActualizarProductoRequest solicitud)
    {
        var resultado = new ResultadoValidacion();
        var nombre = solicitud.Nombre?.Trim() ?? string.Empty;

        if (nombre.Length == 0)
        {
            resultado.Agregar(nameof(solicitud.Nombre), "El nombre es obligatorio.");
        }
        else if (nombre.Length > NombreMaximo)
        {
            resultado.Agregar(nameof(solicitud.Nombre), $"El nombre no puede superar {NombreMaximo} caracteres.");
        }

        if (solicitud.Descripcion is { Length: > DescripcionMaxima })
        {
            resultado.Agregar(nameof(solicitud.Descripcion), $"La descripcion no puede superar {DescripcionMaxima} caracteres.");
        }

        if (solicitud.Precio < 0)
        {
            resultado.Agregar(nameof(solicitud.Precio), "El precio no puede ser negativo.");
        }
        else if (solicitud.Precio > PrecioMaximo)
        {
            resultado.Agregar(nameof(solicitud.Precio), "El precio supera el maximo permitido.");
        }
        else if (decimal.Round(solicitud.Precio, 2) != solicitud.Precio)
        {
            resultado.Agregar(nameof(solicitud.Precio), "El precio admite como maximo dos decimales.");
        }

        if (solicitud.Version <= 0)
        {
            resultado.Agregar(nameof(solicitud.Version), "Debe enviar la version del producto que se edito.");
        }

        return resultado;
    }
}
