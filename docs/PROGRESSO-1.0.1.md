# Acompanhamento da versão 1.0.1

## Estado

Desenvolvimento iniciado em 01/12/2026. A versão 1.0.0 permanece publicada; nenhuma alteração no servidor ou no MikroTik foi realizada por este trabalho.

## Investigação inicial da lacuna

- O histórico é gravado a cada 30 s por padrão, mas a coleta aguarda sequencialmente hardware, identificação, gravação SQLite, consulta e renderização do gráfico antes de iniciar o atraso de 5 s para a próxima leitura. Isso pode estender a cadência; ainda não há evidência de que tenha causado a lacuna observada entre 00h04 e 00h17.
- `_lastHistoryWrite` é atualizado antes de `AppendAsync`. Se a gravação falhar, a próxima tentativa espera outro intervalo completo.
- `HistorySeriesBuilder` separa segmentos quando faltam leituras ou quando o intervalo ultrapassa 90 s na configuração padrão. Essa regra representa lacunas verdadeiras, mas não informa por que ocorreram.
- A redução de pontos descarta segmentos inteiros quando há segmentos demais; esse caso pode ocultar dados sem indicar descarte.
- O gráfico compacto ajusta 30 px à variação mínima e máxima observada e usa `Stretch="Fill"`. Isso explica a amplificação visual de uma oscilação de 1 °C.
- A coleta agora compensa o tempo gasto no ciclo antes do próximo intervalo. A última gravação é marcada somente após sucesso; falhas SQLite são exibidas e tentadas novamente no ciclo seguinte. O gráfico expandido é carregado sem bloquear a próxima coleta.
- O diagnóstico registra intervalo e duração da consulta, último sucesso do histórico e erro SQLite. O log limitado registra início, encerramento e atrasos relevantes, sem valores de credenciais.
- Os divisores térmicos padrão da nova instalação foram alterados de 10 para 1 conforme a medição informada para o CCR1072; configurações JSON existentes continuam com seus valores salvos. O teste de conversão parcial foi atualizado para refletir a escala nova.
- Sem os registros relevantes do servidor, a causa da lacuna real não está confirmada. A investigação não usará credenciais nem acesso ao equipamento real.

## Etapas

- [x] Ler regras, design, documentação e código principal; preservar a Release 1.0.0.
- [x] Identificar os caminhos que podem atrasar coleta e gravação.
- [x] Corrigir a escala e a proporcionalidade temporal do gráfico compacto; conferir capturas no LayoutQa.
- [x] Melhorar horários, tooltips, estatísticas e visualização de lacunas do gráfico expandido; medir cobertura do trecho registrado.
- [x] Evitar classificação estável com amostras esparsas; analisar trecho contínuo recente e informar a janela usada.
- [x] Ampliar a imagem local do CCR1072 e centralizá-la quando não há metadados de modelo/RouterOS; manter a identidade SNMP independente.
- [x] Implementar modo barra, bandeja e instância única. LayoutQa verificou alternância, duplo clique, dimensões, restauração e ocultação. Em pasta limpa, somente o EXE iniciou; a segunda instância saiu e o comando local de encerramento respondeu OK.
- [x] Revisar inicialização, publicação em executável único e atualizador PowerShell. O EXE de teste iniciou sozinho em pasta limpa; a confirmação em servidor sem SDK ainda está pendente. O atualizador passou testes locais de seleção, digest, host e ZIP; a troca completa ainda será validada com o pacote final.
- [x] Testar 42 testes de núcleo, LayoutQa, script PowerShell 5.1 e instalação limpa. O ensaio do atualizador usou também o ZIP 1.0.0 real, verificou encerramento, substituição, reabertura, rollback simulado e preservação de settings.json em pasta isolada.
- [x] Gerar publicação autocontida Windows x64 e ZIP com EXE, atualizador e guia curto. SHA-256: `7B4DD4A7A29D9450801AF11F998EE71287D92D0D06149987C41F0EBE4B67F93F`.
- [x] Auditar os arquivos atuais, diferenças históricas desde a 1.0.0, .gitignore e ZIP: nenhuma credencial, token, IP interno ou dado da Barra Connect identificado. Commits incrementais concluídos; pacote pronto para a pre-release 1.0.1.
