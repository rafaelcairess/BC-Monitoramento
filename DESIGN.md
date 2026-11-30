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

- A tela recolhida mostra equipamento, conexão, Placa 1, CPU, Placa 2, atualização, simulação e acesso aos detalhes.
- Em largura abaixo de 300 unidades, usar disposição compacta. Em largura a partir de 500 e altura baixa, usar disposição horizontal. As demais combinações usam disposição padrão. Os limiares são da **área da janela**, em WPF, não os valores de breakpoint de WinUI.
- `Ver mais` amplia a própria janela. Informações técnicas ficam dentro de `Diagnóstico SNMP`, recolhido inicialmente. A área adicional tem rolagem própria.
- A barra de título nativa é preservada. O DWM recebe apenas a preferência de legenda escura quando suportada.
- Posição e dimensões são salvas em `%LOCALAPPDATA%\BCThermal\window.json` e restauradas dentro da área útil de um monitor.

## Limite mínimo

A janela usa mínimo funcional de **240 × 190** unidades. O caso de referência 240 × 200 é suportado; 560 × 160 fica abaixo do mínimo vertical e será apresentado com 190 unidades de altura. Em monitores cuja área útil não comporta a expansão completa, os detalhes usam rolagem e a base reduz espaço antes de sair da tela. A operação principal deve permanecer visível.

## Evolução

Histórico, gráficos e tendências podem ser adicionados como seções progressivas dentro da expansão. Não duplicar indicadores essenciais em novas abas ou cards. Reavaliar cada elemento pelo que ajuda o operador a decidir.

Referências conceituais: [Windows responsive design](https://learn.microsoft.com/windows/apps/design/layout/responsive-design), [progressive disclosure](https://www.nngroup.com/articles/progressive-disclosure/) e [Grafana best practices](https://grafana.com/docs/grafana/latest/visualizations/dashboards/build-dashboards/best-practices/). O projeto usa APIs WPF e Win32, não APIs de layout exclusivas de WinUI.

Capturas de validação e limites medidos: [docs/visual](docs/visual/README.md).
