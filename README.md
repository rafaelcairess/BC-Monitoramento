# BC Monitoramento

Monitor compacto de temperatura para NOC, feito em C#/.NET 10 e WPF. A Placa 1 é o indicador principal. A versão inicial consulta apenas três temperaturas por SNMPv2c de leitura e oferece simulação para uso fora da rede do provedor.

## Requisitos

- Windows x64 com .NET SDK 10 para desenvolvimento.
- Windows Server 2022 x64 é o alvo de publicação; o executável publicado é autocontido.

## Executar localmente

```powershell
dotnet restore BCThermal.slnx
dotnet run --project src/BCThermal/BCThermal.csproj
```

O aplicativo inicia em **simulação**, com IP de documentação `192.0.2.1`. Em Configurações, escolha estável, elevada, crítica, sem comunicação, recuperação ou oscilação gradual. A indicação **SIMULAÇÃO** permanece visível em todos os layouts. Use **Ver mais** para expandir a janela e abra **Diagnóstico SNMP** apenas quando precisar dos valores brutos e OIDs.

## SNMP real

Em Configurações, informe o IP do equipamento, a porta UDP, a comunidade de leitura e desative a simulação. Use **Testar conexão** para uma consulta explícita dos três OIDs. O botão mostra o valor bruto e o tipo da Placa 1. Compare com `/system health gauges print` no equipamento e ajuste os divisores por sensor se necessário. Consulte [validação no servidor](docs/validacao-servidor.md).

Nenhum valor de comunidade é incluído no código. As preferências ficam em `%LOCALAPPDATA%\BCThermal\settings.json`; a comunidade é cifrada com DPAPI no arquivo `community.dat` para a conta Windows atual. O log local limitado fica em `errors.log` e registra somente contexto fixo e o tipo da exceção.

A posição e o tamanho da janela ficam em `%LOCALAPPDATA%\BCThermal\window.json`. Veja as diretrizes em [DESIGN.md](DESIGN.md).

## Compilar, testar e publicar

```powershell
dotnet build BCThermal.slnx -c Release
dotnet test BCThermal.slnx -c Release
dotnet publish src/BCThermal/BCThermal.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false -o publish/win-x64
```

Execute `publish\win-x64\BCThermal.exe` na máquina alvo. O SDK não é necessário nela. A distribuição pode conter arquivos auxiliares gerados pelo `dotnet publish`; mantenha todo o conteúdo da pasta. O aplicativo não instala serviços nem altera o MikroTik.

## Organização

- `src/BCThermal.Core`: modelos, OIDs, regras e coletores SNMP/simulação.
- `src/BCThermal`: WPF, view model, janelas, configurações e log.
- `tests/BCThermal.Tests`: testes das regras e da simulação.
- `docs/validacao-servidor.md`: procedimento de implantação e validação.

## Limites da V1

O sinal principal representa a temperatura da placa, não a temperatura ambiente. Não há histórico, gráficos, alertas externos ou telemetria. A resposta SNMP e a escala dos sensores ainda devem ser validadas na rede autorizada. A documentação da MikroTik descreve valores de temperatura SNMP multiplicados por 10 em muitos casos; por isso cada divisor é ajustável.

Referências: [SNMP MikroTik](https://help.mikrotik.com/docs/spaces/ROS/pages/8978519/SNMP), [Health MikroTik](https://help.mikrotik.com/docs/spaces/ROS/pages/25690117/Health), [SharpSnmpLib](https://github.com/lextudio/sharpsnmplib), [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/).
