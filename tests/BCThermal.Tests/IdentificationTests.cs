using BCThermal.Core.Models;
using BCThermal.Core.Services;
using Lextm.SharpSnmpLib;

namespace BCThermal.Tests;

public sealed class IdentificationTests
{
    [Fact]
    public void ParsesIdentityModelAndRouterOsVersionFromDocumentedOids()
    {
        Assert.Equal("1.3.6.1.2.1.1.5.0", SensorOids.Identity);
        Assert.Equal("1.3.6.1.4.1.14988.1.1.7.9.0", SensorOids.BoardName);
        Assert.Equal("1.3.6.1.4.1.14988.1.1.4.4.0", SensorOids.RouterOsVersion);
        var values = new Dictionary<string, Variable>
        {
            [SensorOids.Identity] = new(new ObjectIdentifier(SensorOids.Identity), new OctetString("NOC-CCR")),
            [SensorOids.BoardName] = new(new ObjectIdentifier(SensorOids.BoardName), new OctetString("CCR1072-1G-8S+")),
            [SensorOids.RouterOsVersion] = new(new ObjectIdentifier(SensorOids.RouterOsVersion), new OctetString("7.20.1"))
        };
        var result = SnmpIdentificationCollector.Parse(values, DateTimeOffset.UtcNow);
        Assert.Equal("NOC-CCR", result.Identity.Value);
        Assert.Equal("CCR1072-1G-8S+", result.BoardName.Value);
        Assert.Equal("7.20.1", result.RouterOsVersion.Value);
        Assert.Equal("OctetString", result.Identity.DataType);
    }

    [Fact]
    public void MissingIdentificationValuesRemainUnavailable()
    {
        var values = new Dictionary<string, Variable>
        {
            [SensorOids.Identity] = new(new ObjectIdentifier(SensorOids.Identity), new Integer32(123))
        };
        var result = SnmpIdentificationCollector.Parse(values, DateTimeOffset.UtcNow);
        Assert.Null(result.Identity.Value);
        Assert.Equal("123", result.Identity.RawValue);
        Assert.Equal("Ausente", result.BoardName.DataType);
        Assert.Null(result.RouterOsVersion.Value);
    }

    [Fact]
    public void WarnsOnlyWhenOnlineSensorOrKnownModelIsIncompatible()
    {
        var temperatures = new ThermalSnapshot(true, false, DateTimeOffset.UtcNow,
            new("CPU", SensorOids.Cpu, "Ausente", "—", null),
            new("Placa 1", SensorOids.Board1, "Ausente", "—", null),
            new("Placa 2", SensorOids.Board2, "Integer32", "340", 34), "Resposta parcial");
        var identification = new DeviceIdentification(DateTimeOffset.UtcNow,
            new("Identidade", SensorOids.Identity, "OctetString", "Outro", "Outro"),
            new("Modelo", SensorOids.BoardName, "OctetString", "CCR2004", "CCR2004"),
            new("RouterOS", SensorOids.RouterOsVersion, "Ausente", "—", null));
        var warning = CompatibilityAssessment.Warning(temperatures, null, identification);
        Assert.Contains("CCR2004", warning);
        Assert.Contains("Placa 1", warning);
        Assert.Contains("CPU", warning);
        Assert.Null(CompatibilityAssessment.Warning(temperatures with { IsOnline = false }, null, identification));
    }

    [Fact]
    public async Task ZeroOnSecondPowerSupplyIsAvailableReading()
    {
        var settings = new AppSettings();
        var hardware = await new SimulationHardwareCollector().ReadAsync(settings, "", CancellationToken.None);
        var temperatures = await new SimulationCollector().ReadAsync(settings, "", CancellationToken.None);
        var warning = CompatibilityAssessment.Warning(temperatures, hardware, null);
        Assert.Null(warning);
    }

    [Fact]
    public void PartialSnmpResponseKeepsRawValuesAndLeavesMissingSensorsUnavailable()
    {
        var values = new Dictionary<string, Variable>
        {
            [SensorOids.Cpu] = new(new ObjectIdentifier(SensorOids.Cpu), new Integer32(480)),
            [SensorOids.Board2] = new(new ObjectIdentifier(SensorOids.Board2), new Integer32(340))
        };
        var snapshot = SnmpCollector.ParseResponse(new AppSettings(), values, DateTimeOffset.UtcNow);
        Assert.True(snapshot.IsOnline);
        Assert.Null(snapshot.Board1.Celsius);
        Assert.Equal("Ausente", snapshot.Board1.DataType);
        Assert.Equal("480", snapshot.Cpu.RawValue);
        Assert.Equal(48, snapshot.Cpu.Celsius);
        Assert.Contains("parcial", snapshot.Detail);
        Assert.Contains("Placa 1", CompatibilityAssessment.Warning(snapshot, null, null));
    }

    [Fact]
    public void PartialHardwareResponsePreservesZeroAndReportsMissingFans()
    {
        var values = new Dictionary<string, Variable>
        {
            [SensorOids.Psu2Voltage] = new(new ObjectIdentifier(SensorOids.Psu2Voltage), new Integer32(0))
        };
        var hardware = SnmpHardwareCollector.ParseResponse(new AppSettings(), values, DateTimeOffset.UtcNow);
        Assert.Equal(0, hardware.Value(SensorOids.Psu2Voltage));
        Assert.Null(hardware.Value(SensorOids.Fan1));
        Assert.Contains("parcial", hardware.Detail);
    }

    [Fact]
    public async Task OutOfRangeTemperatureDoesNotPassCompatibilityCheck()
    {
        var settings = new AppSettings();
        var temperatures = await new SimulationCollector().ReadAsync(settings, "", CancellationToken.None);
        var invalid = temperatures with { Board1 = temperatures.Board1 with { Celsius = 360 } };
        Assert.Contains("Placa 1", CompatibilityAssessment.Warning(invalid, null, null));
        Assert.Equal(ThermalLevel.Unavailable, ThermalRules.Evaluate(invalid, settings));
    }
}
