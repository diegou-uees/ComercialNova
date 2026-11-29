using ComercialNova.Application.DTOs.Comunes;
using ComercialNova.Application.DTOs.Inventario;
using ComercialNova.Application.DTOs.Pedidos;
using ComercialNova.Domain.Enums;

namespace ComercialNova.Application.Validators;

public sealed class PedidoFiltroValidator : IValidador<PedidoFiltro>
{
    public ResultadoValidacion Validar(PedidoFiltro filtro)
    {
        var resultado = ValidacionPaginacion.Validar(filtro);

        if (filtro.Estado is not null && !CodigosBaseDatos.IntentarEstadoPedido(filtro.Estado, out _))
        {
            resultado.Agregar(nameof(filtro.Estado),
                $"Estado no valido. Valores permitidos: {string.Join(", ", CodigosBaseDatos.CodigosEstadoPedido)}.");
        }

        ValidacionPaginacion.ValidarRango(resultado, filtro.Desde, filtro.Hasta);
        return resultado;
    }
}

public sealed class MovimientoFiltroValidator : IValidador<MovimientoFiltro>
{
    public ResultadoValidacion Validar(MovimientoFiltro filtro)
    {
        var resultado = ValidacionPaginacion.Validar(filtro);

        if (filtro.Tipo is not null && !CodigosBaseDatos.IntentarTipoMovimiento(filtro.Tipo, out _))
        {
            resultado.Agregar(nameof(filtro.Tipo),
                $"Tipo no valido. Valores permitidos: {string.Join(", ", CodigosBaseDatos.CodigosTipoMovimiento)}.");
        }

        ValidacionPaginacion.ValidarRango(resultado, filtro.Desde, filtro.Hasta);
        return resultado;
    }
}

public sealed class PagarPedidoValidator : IValidador<PagarPedidoRequest>
{
    public ResultadoValidacion Validar(PagarPedidoRequest solicitud)
    {
        var resultado = new ResultadoValidacion();

        if (solicitud.Metodo is null || !Enum.IsDefined(solicitud.Metodo.Value))
        {
            resultado.Agregar(nameof(solicitud.Metodo), "Metodo de pago requerido: EFECTIVO, TARJETA o TRANSFERENCIA.");
        }

        if (solicitud.Referencia is { Length: > 120 })
        {
            resultado.Agregar(nameof(solicitud.Referencia), "La referencia no puede superar 120 caracteres.");
        }

        return resultado;
    }
}

public static class ValidacionPaginacion
{
    public static ResultadoValidacion Validar(PaginacionQuery paginacion)
    {
        var resultado = new ResultadoValidacion();

        if (paginacion.Pagina < 1)
        {
            resultado.Agregar(nameof(paginacion.Pagina), "La pagina debe ser mayor o igual a 1.");
        }

        if (paginacion.TamanoPagina is < 1 or > PaginacionQuery.TamanoMaximo)
        {
            resultado.Agregar(nameof(paginacion.TamanoPagina), $"El tamano de pagina debe estar entre 1 y {PaginacionQuery.TamanoMaximo}.");
        }

        return resultado;
    }

    public static void ValidarRango(ResultadoValidacion resultado, DateTimeOffset? desde, DateTimeOffset? hasta)
    {
        if (desde.HasValue && hasta.HasValue && desde > hasta)
        {
            resultado.Agregar("Desde", "La fecha inicial no puede ser posterior a la final.");
        }
    }
}
