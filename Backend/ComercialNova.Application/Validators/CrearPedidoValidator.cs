using ComercialNova.Application.DTOs.Pedidos;

namespace ComercialNova.Application.Validators;

/// <summary>
/// Reglas de forma del pedido. Las reglas que dependen de datos (cliente/producto activos) las aplica el servicio.
/// </summary>
public sealed class CrearPedidoValidator : IValidador<CrearPedidoRequest>
{
    public const int MaximoLineas = 100;
    public const int CantidadMaximaPorLinea = 10_000;

    public ResultadoValidacion Validar(CrearPedidoRequest solicitud)
    {
        var resultado = new ResultadoValidacion();

        if (solicitud.ClienteId <= 0)
        {
            resultado.Agregar(nameof(solicitud.ClienteId), "Debe indicar un cliente valido.");
        }

        if (solicitud.BodegaId <= 0)
        {
            resultado.Agregar(nameof(solicitud.BodegaId), "Debe indicar una bodega valida.");
        }

        if (solicitud.Observaciones is { Length: > 1000 })
        {
            resultado.Agregar(nameof(solicitud.Observaciones), "Las observaciones no pueden superar 1000 caracteres.");
        }

        var lineas = solicitud.Lineas ?? new List<LineaPedidoRequest>();
        if (lineas.Count == 0)
        {
            resultado.Agregar(nameof(solicitud.Lineas), "El pedido debe tener al menos un producto.");
            return resultado;
        }

        if (lineas.Count > MaximoLineas)
        {
            resultado.Agregar(nameof(solicitud.Lineas), $"El pedido admite como maximo {MaximoLineas} lineas.");
        }

        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];
            var prefijo = $"{nameof(solicitud.Lineas)}[{i}]";

            if (linea is null)
            {
                resultado.Agregar(prefijo, "La linea no puede ser nula.");
                continue;
            }

            if (linea.ProductoId <= 0)
            {
                resultado.Agregar($"{prefijo}.{nameof(linea.ProductoId)}", "Debe indicar un producto valido.");
            }

            if (linea.Cantidad <= 0)
            {
                resultado.Agregar($"{prefijo}.{nameof(linea.Cantidad)}", "La cantidad debe ser mayor que cero.");
            }
            else if (linea.Cantidad > CantidadMaximaPorLinea)
            {
                resultado.Agregar($"{prefijo}.{nameof(linea.Cantidad)}", $"La cantidad no puede superar {CantidadMaximaPorLinea}.");
            }
        }

        // nova.detalle_pedido tiene UNIQUE(pedido_id, producto_id): no se admiten productos repetidos.
        var repetidos = lineas
            .Where(l => l is not null && l.ProductoId > 0)
            .GroupBy(l => l.ProductoId)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (repetidos.Count > 0)
        {
            resultado.Agregar(nameof(solicitud.Lineas),
                $"Cada producto debe aparecer una sola vez. Repetidos: {string.Join(", ", repetidos)}.");
        }

        return resultado;
    }
}
