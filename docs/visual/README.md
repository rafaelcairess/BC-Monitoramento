# Revisão visual do BC Monitoramento

Estas capturas mostram a área cliente real renderizada pelo WPF com dados de prévia, sem credenciais ou acesso SNMP. A barra de título nativa não aparece nas imagens.

- Compacto 240 × 200: [normal](compacto-normal.png), [atenção](compacto-atencao.png), [crítico](compacto-critico.png), [offline](compacto-offline.png).
- Padrão 320 × 300: [prévia](padrao.png).
- Análise no layout padrão: [aquecimento progressivo](aquecimento-progressivo.png) e [recuperação térmica](recuperacao-termica.png).
- Horizontal: [560 × 190](horizontal-560x190.png). O pedido de 560 × 160 foi limitado à altura mínima funcional de 190.
- Expansão com dados simulados de hardware: [prévia](expandido-simulacao.png).
- Histórico com amostras sintéticas distribuídas por 15 minutos, limites e sparkline: [prévia](historico-com-dados.png).
- Expansão e diagnóstico recolhível: [prévia](diagnostico-expandido.png).
- Configurações: [prévia](configuracoes.png).

Foram renderizadas também as combinações 280 × 240, 400 × 400 e 800 × 600 nos seis estados; o redimensionamento percorreu 57 larguras sem exceção. A expansão perto da borda inferior permaneceu dentro da área útil, o recolhimento restaurou 320 × 300 e uma posição salva fora da tela foi recuperada para a área visível. As capturas expandidas usam apenas dados simulados ou sintéticos, sem acesso ao MikroTik.

Em uma execução limpa de validação, a seção expandida consumiu cerca de 0,11 s de CPU em 3 s de relógio; minimizada, cerca de 0,03 s em 3 s. Os valores dependem da máquina e da sessão gráfica. A rotação é limitada a quatro atualizações por segundo e para ao recolher ou minimizar.

O monitor de validação estava em **100% de DPI**. 125% e 150%, o visual da barra de título no Windows Server 2022 e o comportamento por RealVNC precisam ser conferidos no ambiente alvo.
