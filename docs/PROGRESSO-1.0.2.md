# BC Monitoramento 1.0.2 — progresso e validação local

## Estado

- Branch `work/1.0.2`. Candidata local; nenhuma tag ou Release 1.0.2 foi publicada. A aprovação visual do operador é necessária antes da publicação.
- A 1.0.1 voltou a funcionar no provedor. A causa da falha SNMP temporária continua desconhecida; o mecanismo de comunicação e os OIDs não foram alterados. Nenhuma ação foi feita no servidor ou MikroTik.

## Gráficos e dashboard

- Legenda identifica Placa 1, CPU e Placa 2 (quando selecionadas), alerta e crítico da Placa 1 com temperatura e cor correspondentes. Os eixos indicam °C e horários/datas conforme o período.
- O compacto apresenta escala, horários, limites, extremos e tooltip. O expandido apresenta mínima, média, máxima, última leitura histórica, cobertura, registros esperados, válidos e indisponíveis, trechos e maior intervalo sem registro.
- A cobertura agrupa coletas quase simultâneas pelo intervalo esperado e evita indicar 100% com uma única amostra. A redução de pontos conserva extremos, primeira e última amostra e não une segmentos separados por lacunas.
- No LayoutQa, o dashboard expandido em 960 × 720 mostrou gráfico, análise, quatro ventoinhas e energia sem rolagem. O tamanho 640 × 480 usa rolagem. Capturas de 15 min, 1 h, 6 h, 24 h e 7 d, tamanhos 640 × 480, 960 × 720 e 1200 × 800, DPI 100%, 125% e 150%, além dos modos compacto e barra, foram geradas em `tools/LayoutQa/bin/Release/net10.0-windows10.0.19041.0/results/`.
- O modo barra passou a exibir a identidade real do equipamento como título, com faixa azul e cabeçalho grafite. Mantém temperatura, estado, conexão, simulação quando ativa, restauração e fechamento. O LayoutQa foi isolado da proteção de instância única para permitir capturas enquanto o aplicativo local estiver aberto.
- Após esclarecimento do comportamento desejado, a janela compacta tem cabeçalho baixo, sem nome nem botões extras, com apenas um X que a oculta na bandeja. A identidade real permanece no conteúdo. Uma nova execução abre o compacto mesmo que a barra tenha sido o último modo usado.
- A preferência de cantos retos do DWM evita que o Windows 11 recorte as pontas da faixa azul; o layout usa alinhamento a pixels. Em sistemas anteriores, o atributo opcional pode não existir.
- Após a revisão visual, a barra de 420 × 44 separa temperatura e estado na faixa superior da identidade do equipamento na faixa inferior, com linha azul entre elas. A largura continua ajustável; não foi adicionada coleta de tráfego.

## Diagnóstico e ensaios

- O diagnóstico SNMP sanitizado registra etapa, duração em milissegundos, tipos da cadeia de exceções, código de erro do socket quando houver e runtime; não registra comunidade, mensagens de exceção nem pacotes.
- 44 testes automatizados passaram em Release. LayoutQa passou, incluindo estados desconectado, alerta, crítico, múltiplos tamanhos, reinicialização e modos de janela.
- O executável autocontido, single-file, realizou GET/RESPONSE SNMPv2c real contra agente UDP local e recebeu três leituras válidas. O teste passou na pasta de publicação, em pasta limpa e em pasta com DLLs antigas da 1.0.0.
- Atualização local da 1.0.1 em execução para 1.0.2 passou. Falha de inicialização simulada acionou rollback; configurações e arquivo de histórico de teste conservaram seus hashes. O script do atualizador passou na verificação estática. O ensaio não substitui teste no Windows Server 2022.
- O ZIP contém somente `BCThermal.exe`, `Atualizar-BC.ps1` e `LEIA-ME.txt`. Dados locais, logs e credenciais não integram o pacote.

## Artefatos locais

- EXE: `publish/1.0.2-win-x64/BCThermal.exe`.
- ZIP: `dist/BC-Monitoramento-1.0.2-win-x64.zip`.
- SHA-256 do ZIP: `575A2CB1A5F99114A0255644FAC81BE42CA6EFF8709B7EE53FCA33F1B9ECBCA6` (também em `dist/BC-Monitoramento-1.0.2-win-x64.zip.sha256`).

## Limites da validação

- A comunicação SNMP real, a escala dos sensores, o diagnóstico e a atualização ainda precisam de validação no servidor do provedor. Os testes com agente UDP local não reproduzem firewall, conta Windows ou rede de produção.
- A captura de 7 dias usa histórico simulado e esparso para verificar escala e lacunas; ainda é necessária observação com histórico real contínuo.
