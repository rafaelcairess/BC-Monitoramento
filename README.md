<div align="center">

# BC Monitoramento

**Monitoramento térmico de infraestrutura MikroTik, desenvolvido para a rotina de um NOC.**

Acompanhe temperaturas, ventilação, alimentação e tendências térmicas em uma interface desktop discreta, sem alterar a configuração do roteador.

<p>
  <a href="https://github.com/rafaelcairess/BC-Monitoramento/releases/tag/v1.0.2"><img alt="Versão 1.0.2 pré-release" src="https://img.shields.io/badge/versão-1.0.2%20pré--release-64748b?style=for-the-badge"></a>
  <img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-0078D4?style=for-the-badge&logo=windows&logoColor=white">
  <img alt="SNMP somente leitura" src="https://img.shields.io/badge/SNMP-somente%20leitura-36865b?style=for-the-badge">
</p>

<p>
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet">
  <img alt="C# e WPF" src="https://img.shields.io/badge/C%23-WPF-512BD4?style=flat-square">
  <img alt="SQLite" src="https://img.shields.io/badge/SQLite-histórico%20local-003B57?style=flat-square&logo=sqlite">
</p>

[**Baixar para Windows**](https://github.com/rafaelcairess/BC-Monitoramento/releases/download/v1.0.2/BC-Monitoramento-1.0.2-win-x64.zip) ·
[Visão do produto](#visão-do-produto) ·
[Instalação](#instalação-no-windows) ·
[Atualizações](#atualizações) ·
[Arquitetura](#arquitetura-e-tecnologias)

<br>

<img src="docs/visual/expandido-simulacao.png" alt="Dashboard expandido do BC Monitoramento com sensores, histórico e análise térmica" width="100%">

<sub>Captura de validação visual com dados simulados, sem informações da rede de produção.</sub>

</div>

## Por que o BC Monitoramento existe?

Em um provedor de internet, acompanhar a temperatura dos equipamentos pode ajudar a identificar condições de aquecimento antes que se tornem críticas. O BC Monitoramento nasceu de uma necessidade operacional da Barra Connect: manter as leituras térmicas de um CCR1072 visíveis ao lado das ferramentas de monitoramento já utilizadas no NOC.

O aplicativo consulta o equipamento via SNMP, registra o histórico localmente e apresenta tendências, sem depender de um serviço em nuvem. A análise é um apoio à investigação, não uma previsão garantida de falhas ou um diagnóstico do sistema de refrigeração.

## Principais recursos

<table>
  <tr>
    <td width="33%" valign="top"><strong>Monitoramento térmico</strong><br>Temperaturas da Placa 1, CPU e Placa 2, com limites configuráveis para a Placa 1.</td>
    <td width="33%" valign="top"><strong>Histórico e tendências</strong><br>Gráficos de 15 minutos a 7 dias, cobertura e análise de aquecimento persistente.</td>
    <td width="33%" valign="top"><strong>Hardware</strong><br>RPM das quatro ventoinhas, consumo, tensão e corrente das fontes.</td>
  </tr>
  <tr>
    <td valign="top"><strong>Operação discreta</strong><br>Modos compacto, expandido e barra; coleta contínua na bandeja do Windows.</td>
    <td valign="top"><strong>Diagnóstico SNMP</strong><br>OIDs, valores brutos, divisores, duração e erros sanitizados.</td>
    <td valign="top"><strong>Atualização simplificada</strong><br>EXE autocontido, atualizador PowerShell, SHA-256, backup e rollback.</td>
  </tr>
</table>

## Visão do produto

<table>
  <tr>
    <td width="35%" valign="top" align="center">
      <img src="docs/visual/compacto-sparkline.png" alt="Monitor compacto com histórico de temperatura" width="100%">
      <p><strong>Monitor compacto</strong></p>
      <sub>Leitura principal e tendência em pouco espaço.</sub>
    </td>
    <td width="65%" valign="top" align="center">
      <img src="docs/visual/analise-completa.png" alt="Painel de análise térmica e histórico" width="100%">
      <p><strong>Análise térmica</strong></p>
      <sub>Variações, tendência e margem até os limites.</sub>
    </td>
  </tr>
  <tr>
    <td valign="top" align="center">
      <img src="docs/visual/compacto-atencao.png" alt="Monitor no estado de atenção" width="100%">
      <p><strong>Estados operacionais</strong></p>
    </td>
    <td valign="top" align="center">
      <img src="docs/visual/historico-series-opcionais.png" alt="Histórico com séries opcionais de CPU e Placa 2" width="100%">
      <p><strong>Histórico multissensor</strong></p>
    </td>
  </tr>
</table>

As imagens acima são capturas de simulação do projeto. A interface foi usada em ambiente real de NOC; as capturas operacionais com detalhes internos não são publicadas. Veja também a [galeria de validação visual](docs/visual/README.md).

## Como funciona

```mermaid
flowchart LR
    A[MikroTik CCR1072] -->|Resposta SNMPv2c| B[Coletor]
    B --> C[SQLite local]
    B --> D[Leituras atuais]
    C --> E[Análise térmica]
    C --> F[Gráficos]
    D --> G[Interface WPF]
    E --> G
    F --> G
    G --> H[Bandeja do Windows]
```

O coletor utiliza exclusivamente SNMP GET. A análise e o armazenamento são locais; a consulta ao GitHub ocorre quando a verificação de atualizações é solicitada.

| Estado da Placa 1 | Limite padrão |
| --- | --- |
| Normal | Abaixo de 39 °C |
| Atenção | A partir de 39 °C |
| Crítico | A partir de 42 °C |

Os limites são configuráveis e não se aplicam automaticamente à CPU ou à Placa 2. Lacunas reais no histórico não são preenchidas artificialmente.

> [!IMPORTANT]
> A versão 1.0.2 é uma pré-release. Os testes locais e a utilização em ambiente real não substituem a homologação de estabilidade no equipamento de destino. A causa da falha temporária de SNMP observada na 1.0.1 permanece desconhecida.

## Arquitetura e tecnologias

| Componente | Uso |
| --- | --- |
| C# / .NET 10 / WPF | Aplicativo desktop para Windows x64 |
| SharpSnmpLib | Consultas SNMPv2c de leitura |
| SQLite | Histórico local, com retenção configurável |
| LiveCharts e SkiaSharp | Gráficos de temperatura |
| DPAPI do Windows | Proteção local da comunidade SNMP por usuário |

## Instalação no Windows

1. Baixe `BC-Monitoramento-1.0.2-win-x64.zip` na [Release v1.0.2](https://github.com/rafaelcairess/BC-Monitoramento/releases/tag/v1.0.2).
2. Extraia o ZIP em uma pasta estável no Windows x64 e execute `BCThermal.exe`. O executável é único e autocontido; não é necessário instalar o .NET na máquina de operação.
3. Em **Configurações**, informe o IP, a porta UDP e a comunidade SNMP de leitura já autorizados. Uma instalação nova inicia em modo real, sem comunidade configurada e sem leitura; o endereço inicial `192.0.2.1` é apenas um exemplo reservado para documentação.
4. Use **Testar conexão** e **Configurações → Diagnóstico SNMP** para conferir OIDs, valores brutos e tipos. Valide os divisores e compare as leituras com o equipamento antes de aceitar a implantação.

As preferências, os bancos e os logs são criados em `%LOCALAPPDATA%\BCThermal`; não acompanham o ZIP. A comunidade fica protegida por DPAPI em `community.dat`, vinculada à conta Windows. Os históricos real (`history.sqlite`) e simulado (`history-simulation.sqlite`) são separados. A retenção padrão é de 90 dias. Os tamanhos e posições dos três modos são preservados separadamente.

## Atualizações

Para atualizar uma instalação existente, use [Atualizar-BC.ps1](Atualizar-BC.ps1) com a mesma conta Windows que executa o monitoramento. A pré-release exige seleção explícita:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Atualizar-BC.ps1 -InstallDir "C:\Outros\BC-Monitoramento" -Version 1.0.2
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
- As escalas observadas no CCR1072 estão [documentadas](docs/RECURSOS-E-IDENTIFICACAO.md). A versão permanece em pré-release até a homologação de estabilidade.

## Autor

Desenvolvido por **[Rafael Caires Pires](https://github.com/rafaelcairess)**, analista de NOC, com foco em redes, automação e infraestrutura.

[LinkedIn](https://www.linkedin.com/in/rafael-caires-pires-58225b238) · [Reportar um problema](https://github.com/rafaelcairess/BC-Monitoramento/issues) · [Releases](https://github.com/rafaelcairess/BC-Monitoramento/releases)
