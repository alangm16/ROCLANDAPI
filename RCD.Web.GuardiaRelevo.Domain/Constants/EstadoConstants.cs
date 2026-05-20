namespace RCD.Web.GuardiaRelevo.Domain.Constants;

public static class EstadoRelevo
{
    public const string Pendiente = "Pendiente";
    public const string EnCurso = "EnCurso";
    public const string Completado = "Completado";
    public const string Incompleto = "Incompleto";
}

public static class EstadoParticipante
{
    public const string Pendiente = "Pendiente";
    public const string EnCurso = "EnCurso";
    public const string Completado = "Completado";
    public const string Expirado = "Expirado";
}

public static class EstadoIncidencia
{
    public const string Abierta = "Abierta";
    public const string Resuelta = "Resuelta";
}

public static class RolParticipante
{
    public const string Saliente = "Saliente";
    public const string Entrante = "Entrante";
}

public static class TipoOrigenIncidencia
{
    public const string NoOk = "NoOk";
    public const string Discrepancia = "Discrepancia";
}