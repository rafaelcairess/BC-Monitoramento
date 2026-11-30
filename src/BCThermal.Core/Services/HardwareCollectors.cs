using System.Globalization;
using System.Net;
using System.Net.Sockets;
using BCThermal.Core.Models;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;

namespace BCThermal.Core.Services;

public interface IHardwareCollector
{
    Task<HardwareSnapshot> ReadAsync(AppSettings settings, string community, CancellationToken cancellationToken);
}

public sealed class SnmpHardwareCollector : IHardwareCollector
{
    public async Task<HardwareSnapshot> ReadAsync(AppSettings settings, string community, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(community)) throw new InvalidOperationException("Configure a comunidade SNMP.");
        if (!IPAddress.TryParse(settings.DeviceAddress, out var ip)) throw new InvalidOperationException("IP inválido.");
        var variables = SensorOids.Hardware.Select(oid => new Variable(new ObjectIdentifier(oid))).ToList();
        var endpoint = new IPEndPoint(ip, settings.SnmpPort);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(settings.TimeoutMilliseconds);
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        using var registration = timeout.Token.Register(() => socket.Dispose());
        var request = new GetRequestMessage(Messenger.RequestCounter.NextId, VersionCode.V2,
            new OctetString(community), variables);
        ISnmpMessage message;
        try { message = await request.GetResponseAsync(endpoint, socket).WaitAsync(timeout.Token).ConfigureAwait(false); }
        catch (Exception ex) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested &&
                                   ex is OperationCanceledException or ObjectDisposedException or SocketException)
        { throw new System.TimeoutException("Tempo limite da consulta de hardware SNMP.", ex); }
        if (message.Pdu().ErrorStatus.ToInt32() != 0)
            throw new InvalidOperationException("A resposta SNMP de hardware indicou erro.");
        var received = message.Variables().ToDictionary(item => item.Id.ToString(), item => item);
        return ParseResponse(settings, received, DateTimeOffset.Now);
    }

    public static HardwareSnapshot ParseResponse(AppSettings settings, IReadOnlyDictionary<string, Variable> received,
        DateTimeOffset timestamp)
    {
        var sensors = Definitions(settings).ToDictionary(definition => definition.Oid,
            definition => Parse(definition, received));
        return new HardwareSnapshot(true, false, timestamp, sensors,
            sensors.Values.All(item => item.Value is not null) ? "Sensores de hardware recebidos." :
                "Resposta de hardware parcial: um ou mais sensores indisponíveis.");
    }

    private static HardwareReading Parse(SensorDefinition definition, IReadOnlyDictionary<string, Variable> received)
    {
        if (!received.TryGetValue(definition.Oid, out var variable))
            return new(definition.Name, definition.Oid, "Ausente", "—", null, definition.Unit);
        var data = variable.Data;
        var type = data.TypeCode;
        var raw = data.ToString() ?? "";
        var numericType = type is SnmpType.Integer32 or SnmpType.Gauge32 or SnmpType.Counter32 or SnmpType.Counter64;
        double? value = numericType && double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            && double.IsFinite(parsed) && parsed >= 0 ? parsed / definition.Divisor : null;
        return new(definition.Name, definition.Oid, type.ToString(), raw, value, definition.Unit);
    }

    private static IReadOnlyList<SensorDefinition> Definitions(AppSettings settings) =>
    [
        new("Fan 1", SensorOids.Fan1, settings.FanDivisor, "RPM"),
        new("Fan 2", SensorOids.Fan2, settings.FanDivisor, "RPM"),
        new("Fan 3", SensorOids.Fan3, settings.FanDivisor, "RPM"),
        new("Fan 4", SensorOids.Fan4, settings.FanDivisor, "RPM"),
        new("Consumo", SensorOids.Power, settings.PowerDivisor, "W"),
        new("Fonte 1 tensão", SensorOids.Psu1Voltage, settings.VoltageDivisor, "V"),
        new("Fonte 2 tensão", SensorOids.Psu2Voltage, settings.VoltageDivisor, "V"),
        new("Fonte 1 corrente", SensorOids.Psu1Current, settings.CurrentDivisor, "A"),
        new("Fonte 2 corrente", SensorOids.Psu2Current, settings.CurrentDivisor, "A")
    ];

    private sealed record SensorDefinition(string Name, string Oid, double Divisor, string Unit);
}

public sealed class SimulationHardwareCollector : IHardwareCollector
{
    public Task<HardwareSnapshot> ReadAsync(AppSettings settings, string community, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var online = settings.Scenario != SimulationScenario.Offline;
        HardwareReading Reading(string name, string oid, double value, string unit) =>
            new(name, oid, "Simulado", value.ToString(CultureInfo.InvariantCulture), online ? value : null, unit);
        var readings = new[]
        {
            Reading("Fan 1", SensorOids.Fan1, 7077, "RPM"),
            Reading("Fan 2", SensorOids.Fan2, 7040, "RPM"),
            Reading("Fan 3", SensorOids.Fan3, 7040, "RPM"),
            Reading("Fan 4", SensorOids.Fan4, 7003, "RPM"),
            Reading("Consumo", SensorOids.Power, 64.1, "W"),
            Reading("Fonte 1 tensão", SensorOids.Psu1Voltage, 12.1, "V"),
            Reading("Fonte 2 tensão", SensorOids.Psu2Voltage, 0, "V"),
            Reading("Fonte 1 corrente", SensorOids.Psu1Current, 5.3, "A"),
            Reading("Fonte 2 corrente", SensorOids.Psu2Current, 0, "A")
        }.ToDictionary(item => item.Oid);
        return Task.FromResult(new HardwareSnapshot(online, true, DateTimeOffset.Now, readings,
            online ? "Sensores simulados." : "Sem dados simulados de hardware."));
    }
}
