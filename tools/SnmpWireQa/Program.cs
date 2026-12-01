using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using BCThermal.Core.Models;
using BCThermal.Core.Services;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Lextm.SharpSnmpLib.Security;

using var agent = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(8));
var testCommunity = "qa-" + Guid.NewGuid().ToString("N");
var port = ((IPEndPoint)agent.Client.LocalEndPoint!).Port;
var responder = Task.Run(async () =>
{
    var packet = await agent.ReceiveAsync(stop.Token);
    var request = MessageFactory.ParseMessages(packet.Buffer, new UserRegistry()).Single();
    if (request.Version != VersionCode.V2 || request.TypeCode() != SnmpType.GetRequestPdu)
        throw new Exception("Consulta recebida não é SNMPv2c GET.");
    var values = request.Variables().Select(variable =>
        new Variable(variable.Id, new Integer32(30))).ToList();
    if (request.Community().ToString() != testCommunity) throw new Exception("Comunidade do teste UDP divergente.");
    var response = new ResponseMessage(request.RequestId(), VersionCode.V2, request.Community(),
        ErrorCode.NoError, 0, values);
    var bytes = response.ToBytes();
    await agent.SendAsync(bytes, packet.RemoteEndPoint, stop.Token);
});
var settings = new AppSettings { DeviceAddress = "127.0.0.1", SnmpPort = port, TimeoutMilliseconds = 5000 };
ThermalSnapshot? result = null;
if (args is ["--app", var appPath])
{
    using var process = Process.Start(new ProcessStartInfo(appPath, $"--snmp-wire-qa {port} {testCommunity}")
    { UseShellExecute = false }) ?? throw new Exception("Aplicativo não iniciou.");
    await process.WaitForExitAsync(stop.Token);
    if (process.ExitCode != 0) throw new Exception($"Aplicativo publicado falhou no GET SNMPv2c: código {process.ExitCode}.");
}
else result = await new SnmpCollector().ReadAsync(settings, testCommunity, stop.Token);
await responder;
if (result is not null && (!result.IsOnline || result.Board1.Celsius != 30 || result.Cpu.Celsius != 30 || result.Board2.Celsius != 30))
    throw new Exception("Resposta SNMPv2c UDP inválida.");
Console.WriteLine("SNMPv2c GET/RESPONSE UDP: 3 sensores válidos.");
