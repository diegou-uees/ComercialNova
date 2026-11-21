namespace ComercialNova.Domain.Enums;

/// <summary>
/// Metodos de pago aceptados por la aplicacion. La columna <c>nova.pago.metodo</c> no tiene CHECK;
/// esta lista es una regla de la aplicacion. Los pagos son simulados.
/// </summary>
public enum MetodoPago
{
    Efectivo,
    Tarjeta,
    Transferencia
}
