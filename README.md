# BC Monitoramento 1.0.0

Monitor térmico e de hardware para NOC, feito em C#/.NET 10 e WPF. A Placa 1 é o indicador principal. O aplicativo consulta três temperaturas, quatro ventoinhas, consumo e tensão/corrente das duas fontes por SNMPv2c de leitura e oferece simulação para uso fora da rede do provedor.

**Estado da versão:** candidata à implantação. A coleta SNMP real e a escala dos sensores ainda precisam ser validadas no servidor do provedor.

## Requisitos

- Windows x64 com .NET SDK 10 para desenvolvimento.
- Windows Server 2022 x64 é o alvo de publicação; o executável publicado é autocontido.

## Executar localmente

```powershell
dotnet restore BCThermal.slnx
dotnet run --project src/BCThermal/BCThermal.csproj
```

Uma instalação nova inicia em **modo SNMP real**, sem comunidade configurada e com o IP de documentação `192.0.2.1`; nenhuma leitura é apresentada até a configuração. A simulação é ativada apenas em Configurações. Nela, escolha estabilidade, aquecimento gradual, temperatura crítica, recuperação térmica, perda de comunicação ou recuperação da comunicação. A indicação **SIMULAÇÃO** permanece visível em todos os layouts enquanto esse modo estiver ativo. **Ver mais** expande a janela com histórico, ventilação, energia e análise térmica. O relatório técnico fica em **Configurações → Diagnóstico SNMP**, com botão para copiá-lo sem credenciais.

As temperaturas são consultadas a cada 5 s por padrão; hardware, a cada 15 s. Uma amostra é gravada em SQLite a cada 30 s, com retenção inicial de 90 dias. Esses valores e os divisores SNMP podem ser alterados nas configurações. Os bancos `history.sqlite` e `history-simulation.sqlite` ficam em `%LOCALAPPDATA%\BCThermal` e nunca misturam os dois modos. Leituras ausentes ficam nulas. O gráfico oferece 15 min, 1 h, 6 h, 24 h e 7 d, além de linhas opcionais de CPU e Placa 2.

## SNMP real

Em Configurações, informe o IP do equipamento, a porta UDP e a comunidade de leitura; mantenha a simulação desativada. Use **Testar conexão** para uma consulta explícita dos três OIDs térmicos. O botão mostra o valor bruto e o tipo da Placa 1. A identificação real (`sysName`), o modelo e a versão do RouterOS são consultados separadamente por SNMP GET; veja [OIDs, fontes e licença da imagem](docs/RECURSOS-E-IDENTIFICACAO.md). Compare os valores térmicos e de hardware com `/system health gauges print` no equipamento e ajuste os divisores por grupo de sensores se necessário. Consulte o [checklist de validação no servidor](docs/validacao-servidor.md).

Nenhum valor de comunidade é incluído no código. As preferências ficam em `%LOCALAPPDATA%\BCThermal\settings.json`; a comunidade é cifrada com DPAPI no arquivo `community.dat` para a conta Windows atual. O log local limitado fica em `errors.log` e registra somente contexto fixo e o tipo da exceção.

Posição e tamanho de cada modo ficam em `%LOCALAPPDATA%\BCThermal\window-modes.json`. A janela inicia compacta em 300 × 240 DIPs; **Ver mais** abre o painel horizontal, e **Recolher** restaura o tamanho e a posição compactos. Veja as diretrizes em [DESIGN.md](DESIGN.md).

A opção **Iniciar com o Windows** é individual para a conta atual e usa `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`; não requer administrador. Se o executável for movido, reative a opção no novo local.

## Compilar, testar e publicar

```powershell
dotnet build BCThermal.slnx -c Release
dotnet test BCThermal.slnx -c Release
dotnet publish src/BCThermal/BCThermal.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false -o publish/win-x64
```

Para repetir a validação visual dos dois modos e gerar capturas locais: `dotnet run --project tools/LayoutQa/LayoutQa.csproj -c Release`. Os resultados e as limitações do teste estão em [docs/visual](docs/visual/README.md).

Para conferir a opção de inicialização do usuário: `dotnet run --project tools/LayoutQa/LayoutQa.csproj -c Release -- --startup-check`. O teste ativa e remove a entrada `HKCU\...\Run` e restaura qualquer valor anterior.

Execute `publish\win-x64\BCThermal.exe` na máquina alvo. O SDK não é necessário nela. A distribuição pode conter arquivos auxiliares gerados pelo `dotnet publish`; mantenha todo o conteúdo da pasta. O aplicativo não instala serviços nem altera o MikroTik.

O pacote para transferência é `dist/BC-Monitoramento-1.0.0-win-x64.zip`, contendo apenas o executável e as DLLs necessárias. Consulte o [guia de instalação no Windows Server 2022](docs/instalacao-windows-server-2022.md), o [checklist de validação](docs/validacao-servidor.md) e o [histórico da versão](CHANGELOG.md). O aplicativo não usa internet durante a execução.

## Organização

- `src/BCThermal.Core`: modelos, OIDs, regras, coletores SNMP/simulação, histórico SQLite e análise estatística.
- `src/BCThermal`: WPF, view model, janelas, configurações e log.
- `tests/BCThermal.Tests`: testes de regras, simulação, histórico e análise.
- `docs/validacao-servidor.md`: procedimento de implantação e validação.

## Limites da validação

O sinal principal representa a temperatura da placa, não a temperatura ambiente. A análise local detecta tendências, sem identificar causa física. A resposta SNMP real e a escala dos sensores ainda devem ser validadas na rede autorizada. Não há alertas externos nem telemetria. Fonte 2 em 0 V pode representar uma fonte ausente; o aplicativo não a classifica como defeituosa.

Referências: [SNMP MikroTik](https://help.mikrotik.com/docs/spaces/ROS/pages/8978519/SNMP), [Health MikroTik](https://help.mikrotik.com/docs/spaces/ROS/pages/25690117/Health), [SharpSnmpLib](https://github.com/lextudio/sharpsnmplib), [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/).
