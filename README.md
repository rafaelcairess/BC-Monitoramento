# BC Monitoramento

**Desenvolvimento 1.0.2:** gráficos e estatísticas refinados, com diagnóstico SNMP sanitizado. A versão 1.0.1 permanece a última Release publicada até a aprovação visual da 1.0.2.

Monitor térmico de infraestrutura para Windows. A versão **1.0.1** é uma **pré-release**. A coleta SNMP real e as escalas do CCR1072 foram confirmadas pelo operador; os novos gráficos, modo barra, bandeja e atualizador ainda precisam ser validados no Windows Server 2022 do provedor.

## Funcionalidades

- Modos barra, compacto e expandido com dimensões independentes; temperatura da Placa 1 em destaque, além de CPU e Placa 2.
- Estado de comunicação, identificação real do equipamento, modelo e versão do RouterOS quando retornados por SNMP.
- Quatro ventoinhas animadas conforme RPM, consumo e leituras das duas fontes de alimentação.
- Histórico de temperaturas com períodos de 15 minutos a 7 dias, indicação de cobertura e análise de tendência térmica. Lacunas reais não são preenchidas artificialmente.
- Fechar para a bandeja mantém a coleta; uma segunda execução restaura a janela existente.
- Diagnóstico SNMP com OIDs, tipos, valores brutos, divisores, horários das consultas e erros, sem incluir a comunidade.
- Simulação ativada apenas nas configurações, sempre identificada na interface e armazenada em banco separado.
- Opção de iniciar com o Windows para a conta atual, sem privilégios administrativos.

O aplicativo consulta o equipamento **somente por SNMP GET**. Não altera a configuração do MikroTik e não depende de internet para monitorar. A verificação manual de atualizações usa o GitHub quando solicitada.

## Tecnologias

| Componente | Uso |
| --- | --- |
| C# / .NET 10 / WPF | Aplicativo desktop para Windows x64 |
| SharpSnmpLib | Consultas SNMPv2c de leitura |
| SQLite | Histórico local, com retenção configurável |
| LiveCharts e SkiaSharp | Gráficos de temperatura |
| DPAPI do Windows | Proteção local da comunidade SNMP por usuário |

## Instalação no Windows

1. Baixe `BC-Monitoramento-1.0.1-win-x64.zip` na [Release v1.0.1](https://github.com/rafaelcairess/BC-Monitoramento/releases/tag/v1.0.1).
2. Extraia o ZIP em uma pasta estável no Windows x64 e execute `BCThermal.exe`. O executável é único e autocontido; não é necessário instalar o .NET na máquina de operação.
3. Em **Configurações**, informe o IP, a porta UDP e a comunidade SNMP de leitura já autorizados. Uma instalação nova inicia em modo real, sem comunidade configurada e sem leitura; o endereço inicial `192.0.2.1` é apenas um exemplo reservado para documentação.
4. Use **Testar conexão** e **Configurações → Diagnóstico SNMP** para conferir OIDs, valores brutos e tipos. Valide os divisores e compare as leituras com o equipamento antes de aceitar a implantação.

As preferências, os bancos e os logs são criados em `%LOCALAPPDATA%\BCThermal`; não acompanham o ZIP. A comunidade fica protegida por DPAPI em `community.dat`, vinculada à conta Windows. Os históricos real (`history.sqlite`) e simulado (`history-simulation.sqlite`) são separados. A retenção padrão é de 90 dias. Os tamanhos e posições dos três modos são preservados separadamente.

Para atualizar uma instalação existente, use [Atualizar-BC.ps1](Atualizar-BC.ps1) com a mesma conta Windows que executa o monitoramento. A pré-release exige seleção explícita:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Atualizar-BC.ps1 -InstallDir "C:\Outros\BC-Monitoramento" -Version 1.0.1
```

O script confirma a operação, valida SHA-256 e o ZIP, encerra a instância de forma cooperativa e cria backup. Consulte o [guia do atualizador](docs/atualizador.md) para detecção automática, execução sem interação e rollback.

Consulte o [guia para Windows Server 2022](docs/instalacao-windows-server-2022.md) e o [checklist de validação no servidor](docs/validacao-servidor.md).

## Desenvolvimento

Requer .NET SDK 10 e Windows para executar a interface WPF.

```powershell
dotnet restore BCThermal.slnx
dotnet build BCThermal.slnx -c Release
dotnet test BCThermal.slnx -c Release
dotnet run --project src/BCThermal/BCThermal.csproj
```

Para gerar uma publicação autocontida Windows x64:

```powershell
dotnet publish src/BCThermal/BCThermal.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -o publish/win-x64
```

O roteiro `dotnet run --project tools/LayoutQa/LayoutQa.csproj -c Release` verifica os layouts e gera [capturas visuais](docs/visual/README.md). A opção de inicialização com Windows pode ser conferida com `dotnet run --project tools/LayoutQa/LayoutQa.csproj -c Release -- --startup-check`. O script `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/TestUpdater.ps1 -Executable publish/win-x64/BCThermal.exe` testa a seleção e validação de pacotes.

## Documentação e limites

- [Mudanças da versão](CHANGELOG.md), [diretrizes visuais](DESIGN.md), [OIDs e origem da imagem](docs/RECURSOS-E-IDENTIFICACAO.md) e [verificações de publicação](docs/publicacao-github.md).
- A Placa 1 é o indicador principal; seus limites padrão são 39 °C para atenção e 42 °C para crítico. A análise indica tendências, sem atribuir causa física.
- A foto do CCR1072 é uma referência visual. A identidade e o modelo exibidos vêm de respostas SNMP; dados ausentes não são inferidos pela imagem.
- A fotografia oficial pertence à MikroTik. Sua redistribuição externa exige a autorização indicada na [documentação do recurso](docs/RECURSOS-E-IDENTIFICACAO.md).
- As escalas observadas no CCR1072 estão [documentadas](docs/RECURSOS-E-IDENTIFICACAO.md). A nova versão permanece em pre-release até a validação dos novos comportamentos no servidor do provedor.
