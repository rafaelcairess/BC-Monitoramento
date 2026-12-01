# BC Monitoramento 1.0.2 — progresso e validação local

## Estado

- A validação visual local foi aprovada para publicação como `v1.0.2` pre-release. A implantação no provedor permanece pendente de verificação SNMP real, escala dos sensores e atualização no servidor.
- A 1.0.1 voltou a funcionar no provedor. A causa da falha SNMP temporária continua desconhecida; o mecanismo de comunicação e os OIDs não foram alterados. Nenhuma ação foi feita no servidor ou MikroTik.

## Gráficos e dashboard

- Legenda identifica Placa 1, CPU e Placa 2 (quando selecionadas), alerta e crítico da Placa 1 com temperatura e cor correspondentes. Os eixos indicam °C e horários/datas conforme o período.
- O compacto apresenta escala, horários, limites, extremos e tooltip. O expandido apresenta mínima, média, máxima, última leitura histórica, cobertura, registros esperados, válidos e indisponíveis, trechos e maior intervalo sem registro.
- A cobertura agrupa coletas quase simultâneas pelo intervalo esperado e evita indicar 100% com uma única amostra. A redução de pontos conserva extremos, primeira e última amostra e não une segmentos separados por lacunas.
- No LayoutQa, o dashboard expandido em 960 × 720 mostrou gráfico, análise, quatro ventoinhas e energia sem rolagem. O tamanho 640 × 480 usa rolagem. Capturas de 15 min, 1 h, 6 h, 24 h e 7 d, tamanhos 640 × 480, 960 × 720 e 1200 × 800, DPI 100%, 125% e 150%, além dos modos compacto e barra, foram geradas em `tools/LayoutQa/bin/Release/net10.0-windows10.0.19041.0/results/`.
- O modo barra exibe a identidade real do equipamento na faixa grafite inferior. Mantém temperatura, estado, conexão, simulação quando ativa, restauração e fechamento. O LayoutQa foi isolado da proteção de instância única para permitir capturas enquanto o aplicativo local estiver aberto.
- Após esclarecimento do comportamento desejado, a janela compacta tem cabeçalho baixo, sem nome nem botões extras, com apenas um X que a oculta na bandeja. A identidade real permanece no conteúdo. Uma nova execução sempre abre o compacto, inclusive após uso do expandido ou da barra.
- A faixa azul foi removida dos modos compacto e barra; a preferência de cantos retos aplicada antes para ela também foi removida. Compacto e expandido compartilham cabeçalho grafite com apenas um X.
- A barra de 420 × 44 separa temperatura e estado na faixa superior da identidade do equipamento na faixa inferior. A largura continua ajustável; não foi adicionada coleta de tráfego.

## Diagnóstico e ensaios

- O diagnóstico SNMP sanitizado registra etapa, duração em milissegundos, tipos da cadeia de exceções, código de erro do socket quando houver e runtime; não registra comunidade, mensagens de exceção nem pacotes.
- 44 testes automatizados passaram em Release. LayoutQa passou, incluindo estados desconectado, alerta, crítico, múltiplos tamanhos, reinicialização e modos de janela.
- O EXE autocontido foi aberto de fato no Windows local: capturas do compacto ativo e inativo, expandido e barra não mostram faixa azul. Os botões X do compacto e expandido ocultaram a janela sem encerrar o processo; a restauração pela bandeja, Ver mais, Recolher, duplo clique para barra, arraste pelo cabeçalho e redimensionamento pela borda passaram.
- O executável autocontido, single-file, realizou GET/RESPONSE SNMPv2c real contra agente UDP local e recebeu três leituras válidas. O teste passou na pasta de publicação, em pasta limpa e em pasta com DLLs antigas da 1.0.0.
- Atualização local da 1.0.1 em execução para 1.0.2 passou. Falha de inicialização simulada acionou rollback; configurações e arquivo de histórico de teste conservaram seus hashes. O script do atualizador passou na verificação estática. O ensaio não substitui teste no Windows Server 2022.
- O ZIP contém somente `BCThermal.exe`, `Atualizar-BC.ps1` e `LEIA-ME.txt`. Dados locais, logs e credenciais não integram o pacote.

## Artefatos locais

- EXE: `publish/1.0.2-win-x64/BCThermal.exe`.
- ZIP: `dist/BC-Monitoramento-1.0.2-win-x64.zip`.
- SHA-256 do ZIP: `093ED1113D6158A3E10B1DC971A76EA52E1AFF1F2EC887B3509FFB71183C2544` (também em `dist/BC-Monitoramento-1.0.2-win-x64.zip.sha256`).

## Limites da validação

- A comunicação SNMP real, a escala dos sensores, o diagnóstico e a atualização ainda precisam de validação no servidor do provedor. Os testes com agente UDP local não reproduzem firewall, conta Windows ou rede de produção.
- A captura de 7 dias usa histórico simulado e esparso para verificar escala e lacunas; ainda é necessária observação com histórico real contínuo.
