# Revisão visual do redesign

Estas capturas mostram a área cliente real renderizada pelo WPF com dados de prévia, sem credenciais ou acesso SNMP. A barra de título nativa não aparece nas imagens.

- Compacto 240 × 200: [normal](compacto-normal.png), [atenção](compacto-atencao.png), [crítico](compacto-critico.png), [offline](compacto-offline.png).
- Padrão 320 × 300: [prévia](padrao.png).
- Horizontal: [560 × 190](horizontal-560x190.png). O pedido de 560 × 160 foi limitado à altura mínima funcional de 190.
- Expansão e diagnóstico recolhível: [prévia](diagnostico-expandido.png).
- Configurações: [prévia](configuracoes.png).

Foram renderizadas também as combinações 280 × 240, 400 × 400 e 800 × 600 nos quatro estados; o redimensionamento percorreu 57 larguras sem exceção. A expansão perto da borda inferior permaneceu dentro da área útil, o recolhimento restaurou 320 × 300 e uma posição salva fora da tela foi recuperada para a área visível.

O monitor de validação estava em **100% de DPI**. 125% e 150%, o visual da barra de título no Windows Server 2022 e o comportamento por RealVNC precisam ser conferidos no ambiente alvo.
