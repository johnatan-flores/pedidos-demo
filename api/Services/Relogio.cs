namespace Pedidos.Api.Services;

/// <summary>Hora oficial do negócio (São Paulo). Todas as datas da agenda são guardadas nesse horário local.</summary>
public class Relogio
{
    private readonly TimeZoneInfo _fuso;

    public Relogio()
    {
        try { _fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch (TimeZoneNotFoundException)
        {
            _fuso = TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "Brasília", "Brasília");
        }
    }

    public virtual DateTime Agora() =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _fuso), DateTimeKind.Unspecified);

    public DateOnly Hoje() => DateOnly.FromDateTime(Agora());
}

