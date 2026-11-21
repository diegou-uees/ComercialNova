using ComercialNova.Application.Exceptions;

namespace ComercialNova.Application.Validators;

/// <summary>Acumula errores por campo y lanza <see cref="ValidacionException"/> si hay alguno.</summary>
public sealed class ResultadoValidacion
{
    private readonly Dictionary<string, List<string>> _errores = new(StringComparer.OrdinalIgnoreCase);

    public bool EsValido => _errores.Count == 0;

    public void Agregar(string campo, string mensaje)
    {
        if (!_errores.TryGetValue(campo, out var lista))
        {
            lista = new List<string>();
            _errores[campo] = lista;
        }

        lista.Add(mensaje);
    }

    public IReadOnlyDictionary<string, string[]> Errores =>
        _errores.ToDictionary(e => e.Key, e => e.Value.ToArray(), StringComparer.OrdinalIgnoreCase);

    public void LanzarSiInvalido()
    {
        if (!EsValido)
        {
            throw new ValidacionException(Errores);
        }
    }
}

public interface IValidador<in T>
{
    ResultadoValidacion Validar(T instancia);
}

public static class ValidadorExtensions
{
    public static void ValidarOLanzar<T>(this IValidador<T> validador, T instancia) =>
        validador.Validar(instancia).LanzarSiInvalido();
}
