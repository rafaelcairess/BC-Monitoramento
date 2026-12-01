# Design do BC Monitoramento

## Direção

Interface de operação para NOC: densa o suficiente para permanecer ao lado de outros monitores, legível à distância e sem decoração que concorra com o estado térmico. Nome visível: **BC Monitoramento**. Os nomes internos de projeto permanecem BCThermal.

## Paleta e tipografia

| Função | Cor |
| --- | --- |
| Fundo | `#191B1E` |
| Superfície | `#222427` |
| Divisória | `#383B40` |
| Texto principal | `#F0F1F2` |
| Texto secundário | `#A4A9AF` |
| Normal | `#83C99A` |
| Atenção | `#E1BA66` |
| Crítico | `#EF7777` |

Usar Segoe UI. Cor semântica comunica estado em texto e marcas pequenas; não colore fundos grandes. Temperatura da Placa 1 usa o maior peso tipográfico. Cantos, quando necessários, usam raio de 4 a 6 unidades. Espaçamento preferido: 4, 8, 12 e 16 unidades. Recursos comuns ficam em `src/BCThermal/Resources/Theme.xaml`.

## Arquitetura dos três modos

- `BarMonitorView`, `CompactMonitorView` e `ExpandedDashboardView` são controles distintos na mesma janela. Eles compartilham o mesmo `MainViewModel`; a troca não cria outra janela nem reinicia coleta SNMP, SQLite ou análise.
- O modo barra usa cerca de **420 × 44 DIPs** por padrão, permite ajuste de largura e separa a leitura térmica na faixa superior escura da identidade SNMP real na faixa inferior grafite, com uma linha azul entre elas. Estado, conexão e acesso ao modo anterior permanecem visíveis. A barra não mede tráfego. Duplo clique na legenda alterna entre barra e modo anterior.
- A janela abre no modo compacto em **300 × 240 DIPs**, com mínimo **240 × 200**. O cabeçalho compacto personalizado é baixo, sem texto e com apenas um X que oculta na bandeja; a identidade real fica no conteúdo. A faixa azul é alinhada aos pixels e o Windows 11 recebe preferência de cantos retos para não recortar suas pontas. Mesmo quando a barra foi o último modo usado, uma nova execução abre a janela compacta. Há uma composição horizontal para janelas largas e baixas. Temperatura, estado, comunicação, CPU, Placa 2, última leitura, simulação e controles permanecem visíveis no mínimo. Resumo e sparkline aparecem quando a altura comporta esses elementos. Não há rolagem no modo compacto.
- O painel expandido abre em **960 × 720 DIPs**, com mínimo **640 × 480**. O cabeçalho mostra a identidade `sysName`, modelo e versão do RouterOS somente quando disponíveis. A foto oficial local é decorativa e não identifica o equipamento conectado. Limites e intervalos permanecem nas configurações. As três temperaturas ficam no topo; gráfico e análise ocupam colunas de proporção aproximada 2:1. Ventilação e energia ficam abaixo. `Recolher` permanece fora da área rolável.
- O diagnóstico técnico completo fica em **Configurações → Diagnóstico SNMP**, com relatório copiável sem credenciais. O dashboard não contém outra área de diagnóstico nem barras de rolagem aninhadas.
- Entre 640 e 799 DIPs, o gráfico passa a ocupar a largura disponível; análise e energia ficam lado a lado, seguidas pelas quatro ventoinhas. A rolagem vertical aparece apenas quando o conteúdo não cabe na área restante.
- Áreas de conteúdo usam linhas `Auto`; a região de investigação usa o espaço restante. O gráfico cresce com a altura do painel dentro de limites próprios. Não se usa `Viewbox` para adaptar a interface inteira.
- O nome **BC Monitoramento** permanece no título da aplicação e na legenda nativa do modo expandido. O compacto mostra a identidade no conteúdo e a barra a mostra na faixa inferior. O DWM recebe a preferência de legenda escura quando suportada.

## Posição e redimensionamento

`DualModePlacementStore` guarda posição, dimensões e estado maximizado de cada modo separadamente em `%LOCALAPPDATA%\BCThermal\window-modes.json`. O arquivo anterior `window.json` é lido uma vez como referência para o primeiro uso do modo compacto. Ao expandir, a geometria compacta é salva; ao recolher, ela é restaurada exatamente quando ainda cabe no monitor. Posições antigas ou fora da tela são ajustadas à área útil. Mudanças de resolução e DPI acionam novo enquadramento ao terminar o movimento ou redimensionamento da janela.

## Histórico e desempenho

Na 1.0.2, as linhas contínuas do histórico expandido não exibem marcadores em cada amostra; pontos isolados mantêm marcador. A legenda identifica os limites configurados exclusivamente para Placa 1. A cobertura considera coletas por intervalo, sem inflar o percentual quando duas instâncias gravaram quase ao mesmo tempo.

- O gráfico expandido usa LiveCharts2, mostra Placa 1 por padrão, permite CPU e Placa 2 e desenha os limites de atenção e crítico. Intervalos: 15 minutos, 1 hora, 6 horas, 24 horas e 7 dias. O compacto usa desenho WPF com escala mínima operacional de 25 a 45 °C e tempo proporcional nos últimos 15 minutos.
- A densidade de rótulos do eixo horizontal acompanha a largura; horários curtos usam `HH:mm`, 24 horas incluem data e horário, e 7 dias mostram a data. Sem sequência suficiente, o gráfico apresenta uma mensagem em vez de uma linha constante artificial.
- Séries são divididas onde há amostras ausentes ou pausas longas. A redução de pontos preserva extremos para manter a leitura em períodos longos.
- Quatro ventoinhas usam vetores WPF com rotação discreta limitada pelo RPM. A rotação para em zero, na ausência de leitura, quando a janela está oculta ou minimizada, quando outro modo é usado ou quando a seção sai da área visível.
- Fechar a janela a oculta na bandeja sem interromper a coleta; o menu permite reabrir, alternar modo ou encerrar de fato. Uma instância por conta e sessão Windows usa mutex e canal local para restauração e encerramento cooperativo.
- O histórico SQLite fica em `%LOCALAPPDATA%\BCThermal`, com arquivo separado para simulação. A interface de coleta e persistência é assíncrona.
- A análise estatística local considera variações, inclinação pela distância real entre amostras, persistência e histerese. O nível térmico operacional da Placa 1 permanece independente dessa classificação.

Referências conceituais: [Windows responsive design](https://learn.microsoft.com/windows/apps/design/layout/responsive-design), [progressive disclosure](https://www.nngroup.com/articles/progressive-disclosure/) e [Grafana best practices](https://grafana.com/docs/grafana/latest/visualizations/dashboards/build-dashboards/best-practices/). O projeto usa APIs WPF e Win32, não APIs de layout exclusivas de WinUI.

Capturas de validação e limites medidos: [docs/visual](docs/visual/README.md).
