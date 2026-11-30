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

## Conteúdo e adaptação

- A tela recolhida mostra equipamento, conexão, Placa 1, CPU, Placa 2, análise curta, atualização, simulação e acesso aos detalhes. O nome do produto aparece apenas na barra de título nativa.
- O sparkline de 15 minutos aparece quando há histórico suficiente e altura disponível. A ausência de amostras não produz uma linha artificial.
- Em largura abaixo de 300 unidades, usar disposição compacta. Em largura a partir de 500 e altura baixa, usar disposição horizontal. As demais combinações usam disposição padrão. Os limiares são da **área da janela**, em WPF, não os valores de breakpoint de WinUI.
- `Ver mais` amplia a própria janela dentro da área útil do monitor. A expansão organiza histórico, ventilação, energia, análise e diagnóstico recolhível. A área adicional tem rolagem escura própria, visível somente quando necessária.
- A barra de título nativa é preservada. O DWM recebe apenas a preferência de legenda escura quando suportada.
- Posição e dimensões são salvas em `%LOCALAPPDATA%\BCThermal\window.json` e restauradas dentro da área útil de um monitor.

## Limite mínimo

A janela usa mínimo funcional de **240 × 190** unidades. O caso de referência 240 × 200 é suportado; 560 × 160 fica abaixo do mínimo vertical e será apresentado com 190 unidades de altura. Em monitores cuja área útil não comporta a expansão completa, os detalhes usam rolagem e a base reduz espaço antes de sair da tela. A operação principal deve permanecer visível.

## Histórico e desempenho

- O gráfico usa LiveCharts2, mostra Placa 1 por padrão, permite CPU e Placa 2 e desenha os limites de atenção e crítico. Intervalos: 15 minutos, 1 hora, 6 horas, 24 horas e 7 dias.
- Séries são divididas onde há amostras ausentes ou pausas longas. A redução de pontos preserva extremos para manter a leitura em períodos longos.
- Quatro ventoinhas usam vetores WPF com rotação discreta limitada pelo RPM. A rotação para em zero, na ausência de leitura, ao recolher os detalhes ou ao minimizar a janela.
- O histórico SQLite fica em `%LOCALAPPDATA%\BCThermal`, com arquivo separado para simulação. A interface de coleta e persistência é assíncrona.
- A análise estatística local considera variações, inclinação pela distância real entre amostras, persistência e histerese. O nível térmico operacional da Placa 1 permanece independente dessa classificação.

Referências conceituais: [Windows responsive design](https://learn.microsoft.com/windows/apps/design/layout/responsive-design), [progressive disclosure](https://www.nngroup.com/articles/progressive-disclosure/) e [Grafana best practices](https://grafana.com/docs/grafana/latest/visualizations/dashboards/build-dashboards/best-practices/). O projeto usa APIs WPF e Win32, não APIs de layout exclusivas de WinUI.

Capturas de validação e limites medidos: [docs/visual](docs/visual/README.md).
