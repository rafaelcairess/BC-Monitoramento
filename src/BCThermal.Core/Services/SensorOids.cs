namespace BCThermal.Core.Services;

public static class SensorOids
{
    public const string Cpu = "1.3.6.1.4.1.14988.1.1.3.100.1.3.17";
    public const string Board1 = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7101";
    public const string Board2 = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7102";
    public const string Power = "1.3.6.1.4.1.14988.1.1.3.100.1.3.16";
    public const string Fan1 = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7001";
    public const string Fan2 = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7002";
    public const string Fan3 = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7003";
    public const string Fan4 = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7004";
    public const string Psu1Voltage = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7201";
    public const string Psu2Voltage = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7202";
    public const string Psu1Current = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7301";
    public const string Psu2Current = "1.3.6.1.4.1.14988.1.1.3.100.1.3.7302";
    public const string Identity = "1.3.6.1.2.1.1.5.0";
    public const string BoardName = "1.3.6.1.4.1.14988.1.1.7.9.0";
    public const string RouterOsVersion = "1.3.6.1.4.1.14988.1.1.4.4.0";
    public const string Uptime = "1.3.6.1.2.1.1.3.0";
    public const string LegacyCpu = "1.3.6.1.4.1.14988.1.1.3.11.0";
    public static readonly string[] Priority = [Cpu, Board1, Board2];
    public static readonly string[] Identification = [Identity, BoardName, RouterOsVersion];
    public static readonly string[] Hardware = [Fan1, Fan2, Fan3, Fan4, Power,
        Psu1Voltage, Psu2Voltage, Psu1Current, Psu2Current];
}
