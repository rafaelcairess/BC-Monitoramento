using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using BCThermal.Core.Models;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;

namespace BCThermal.Core.Services;

public interface IThermalCollector
{
    Task<ThermalSnapshot> ReadAsync(AppSettings settings, string community, CancellationToken cancellationToken);
}

public sealed class SnmpCollector : IThermalCollector
{
    public async Task<ThermalSnapshot> ReadAsync(AppSettings settings, string community, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(community)) throw new InvalidOperationException("Configure a comunidade SNMP.");
        if (!IPAddress.TryParse(settings.DeviceAddress, out var ip)) throw new InvalidOperationException("IP inválido.");
        var variables = SensorOids.Priority.Select(oid => new Variable(new ObjectIdentifier(oid))).ToList();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(settings.TimeoutMilliseconds);
        var endpoint = new IPEndPoint(ip, settings.SnmpPort);
        // A single read-only GET carries all three priority OIDs. Closing the socket
        // on cancellation stops the underlying library operation as well as our wait.
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        using var registration = timeout.Token.Register(() => socket.Dispose());
        var request = new GetRequestMessage(Messenger.RequestCounter.NextId, VersionCode.V2,
            new OctetString(community), variables);
        ISnmpMessage message;
        var started = Stopwatch.GetTimestamp();
        try { message = await request.GetResponseAsync(endpoint, socket).WaitAsync(timeout.Token).ConfigureAwait(false); }
        catch (Exception ex) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested &&
                                   ex is OperationCanceledException or ObjectDisposedException or SocketException)
        { throw new System.TimeoutException("Tempo limite da consulta SNMP.", ex); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        { throw new SnmpQueryException("GET térmico / aguardar resposta UDP", (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, ex); }
        if (message.Pdu().ErrorStatus.ToInt32() != 0)
            throw new InvalidOperationException("A resposta SNMP indicou erro.");
        var response = message.Variables();
        var byOid = response.ToDictionary(item => item.Id.ToString(), item => item);
        return ParseResponse(settings, byOid, DateTimeOffset.Now);
    }

    public static ThermalSnapshot ParseResponse(AppSettings settings, IReadOnlyDictionary<string, Variable> byOid,
        DateTimeOffset timestamp)
    {
        var cpu = Parse("CPU", SensorOids.Cpu, settings.CpuDivisor, byOid);
        var board1 = Parse("Placa 1", SensorOids.Board1, settings.Board1Divisor, byOid);
        var board2 = Parse("Placa 2", SensorOids.Board2, settings.Board2Divisor, byOid);
        return new ThermalSnapshot(true, false, timestamp, cpu, board1, board2,
            new[] { cpu, board1, board2 }.All(item => item.Celsius is not null)
                ? "Resposta SNMP recebida." : "Resposta SNMP parcial: um ou mais sensores indisponíveis.");
    }

    private static SensorReading Parse(string name, string oid, double divisor, IReadOnlyDictionary<string, Variable> values)
    {
        if (!values.TryGetValue(oid, out var variable)) return new(name, oid, "Ausente", "—", null);
        var data = variable.Data;
        var raw = data.ToString() ?? "";
        var numericType = data.TypeCode is SnmpType.Integer32 or SnmpType.Gauge32 or SnmpType.Counter32 or SnmpType.Counter64;
        var numeric = numericType && double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            && double.IsFinite(value) && divisor > 0 ? value / divisor : (double?)null;
        return new(name, oid, data.TypeCode.ToString(), raw, numeric);
    }
}

public sealed class SimulationCollector : IThermalCollector
{
    private int _step;
    public void Reset() => Interlocked.Exchange(ref _step, 0);

    public Task<ThermalSnapshot> ReadAsync(AppSettings settings, string community, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var step = Interlocked.Increment(ref _step);
        var online = settings.Scenario != SimulationScenario.Offline &&
            !(settings.Scenario == SimulationScenario.Recovery && step % 6 < 3);
        double board = settings.Scenario switch
        {
            SimulationScenario.Warning => settings.WarningCelsius + 1,
            SimulationScenario.Critical => settings.CriticalCelsius + 1,
            SimulationScenario.Gradual => 35 + Math.Min(8, step * settings.PollSeconds / 120.0),
            SimulationScenario.Cooling => 44 - Math.Min(9, step * settings.PollSeconds / 120.0),
            _ => 36
        };
        SensorReading Reading(string name, string oid, double value) =>
            new(name, oid, "Simulado", value.ToString(CultureInfo.InvariantCulture), online ? value : null);
        return Task.FromResult(new ThermalSnapshot(online, true, DateTimeOffset.Now,
            Reading("CPU", SensorOids.Cpu, 48), Reading("Placa 1", SensorOids.Board1, board),
            Reading("Placa 2", SensorOids.Board2, 34),
            online ? $"Cenário: {ScenarioName(settings.Scenario)}. Dados simulados." : "Cenário simulado: sem comunicação."));
    }

    private static string ScenarioName(SimulationScenario scenario) => scenario switch
    {
        SimulationScenario.Warning => "temperatura elevada",
        SimulationScenario.Critical => "temperatura crítica",
        SimulationScenario.Recovery => "recuperação da comunicação",
        SimulationScenario.Gradual => "aquecimento gradual",
        SimulationScenario.Cooling => "recuperação térmica",
        _ => "temperatura estável"
    };
}
