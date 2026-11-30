using System.Net;
using System.Net.Sockets;
using BCThermal.Core.Models;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;

namespace BCThermal.Core.Services;

public sealed class SnmpIdentificationCollector
{
    public async Task<DeviceIdentification> ReadAsync(AppSettings settings, string community, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(community)) throw new InvalidOperationException("Configure a comunidade SNMP.");
        if (!IPAddress.TryParse(settings.DeviceAddress, out var ip)) throw new InvalidOperationException("IP inválido.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(settings.TimeoutMilliseconds);
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        using var registration = timeout.Token.Register(() => socket.Dispose());
        var request = new GetRequestMessage(Messenger.RequestCounter.NextId, VersionCode.V2,
            new OctetString(community), SensorOids.Identification.Select(oid => new Variable(new ObjectIdentifier(oid))).ToList());
        ISnmpMessage message;
        try
        {
            message = await request.GetResponseAsync(new IPEndPoint(ip, settings.SnmpPort), socket)
                .WaitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested &&
                                   ex is OperationCanceledException or ObjectDisposedException or SocketException)
        {
            throw new System.TimeoutException("Tempo limite da identificação SNMP.", ex);
        }
        if (message.Pdu().ErrorStatus.ToInt32() != 0)
            throw new InvalidOperationException("A resposta SNMP de identificação indicou erro.");
        var values = message.Variables().ToDictionary(item => item.Id.ToString(), item => item);
        return Parse(values, DateTimeOffset.Now);
    }

    public static DeviceIdentification Parse(IReadOnlyDictionary<string, Variable> values, DateTimeOffset timestamp)
    {
        SnmpTextReading Read(string name, string oid)
        {
            if (!values.TryGetValue(oid, out var variable)) return new(name, oid, "Ausente", "—", null);
            var data = variable.Data;
            var raw = data.ToString() ?? "";
            var value = data.TypeCode == SnmpType.OctetString && !string.IsNullOrWhiteSpace(raw) ? raw.Trim() : null;
            return new(name, oid, data.TypeCode.ToString(), raw, value);
        }
        return new DeviceIdentification(timestamp,
            Read("Identidade (sysName)", SensorOids.Identity),
            Read("Modelo (mtxrBoardName)", SensorOids.BoardName),
            Read("RouterOS (mtxrLicVersion)", SensorOids.RouterOsVersion));
    }
}
