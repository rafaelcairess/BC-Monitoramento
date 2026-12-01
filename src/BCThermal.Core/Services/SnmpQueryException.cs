namespace BCThermal.Core.Services;

public sealed class SnmpQueryException(string stage, long elapsedMilliseconds, Exception inner)
    : Exception("Falha na consulta SNMP.", inner)
{
    public string Stage { get; } = stage;
    public long ElapsedMilliseconds { get; } = elapsedMilliseconds;
}
