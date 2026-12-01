# Revisão visual dos três modos

As capturas mostram a área cliente renderizada pelo WPF. A barra de título personalizada do compacto está incluída; a barra nativa do expandido fica fora da imagem. Os estados compactos usam dados de prévia marcados como simulação; o painel expandido usa o `MainViewModel` em simulação. Nenhuma captura consulta o MikroTik.

## Monitor compacto

- Mínimo **240 × 200**: [normal](compacto-normal.png), [atenção](compacto-atencao.png), [crítico](compacto-critico.png), [offline](compacto-offline.png).
- Inicial **300 × 240**: [normal](padrao.png), [aquecimento progressivo](aquecimento-progressivo.png), [recuperação térmica](recuperacao-termica.png).
- [Altura ampliada 300 × 360](compacto-300x360.png), [sparkline com amostras sintéticas](compacto-sparkline.png), [400 × 250](compacto-400x250.png) e [horizontal 560 × 200](horizontal-560x200.png).

## Painel expandido

- [Mínimo 640 × 480](expandido-640x480.png), [inicial 960 × 720](expandido-simulacao.png), [1200 × 800](expandido-1200x800.png) e [maximizado](expandido-maximizado.png).
- [Sete dias em 640 × 480](historico-7dias.png), [séries opcionais de CPU e Placa 2](historico-series-opcionais.png), [ausência de histórico](historico-sem-dados.png) e [análise completa com tendência](analise-completa.png).
- [Configurações](configuracoes.png) e [Configurações → Diagnóstico SNMP](diagnostico-snmp.png). O dashboard não tem uma área de diagnóstico.

Execute `dotnet run --project tools/LayoutQa/LayoutQa.csproj -c Release` para repetir as capturas. O roteiro percorre 29 larguras expandidas, alterna os modos repetidamente, verifica a restauração compacta após maximizar, testa os cantos do monitor e a recuperação de posição fora da tela, reinicia a janela para conferir a persistência independente e simula o enquadramento após reduzir a área útil para 1366 × 768.

Na 1.0.1, o roteiro também gera `bar-420x40.png` e `compact-300x360-sparkline.png` em `tools/LayoutQa/bin/Release/net10.0-windows10.0.19041.0/results`, verifica duplo clique na legenda, ocultação e restauração pela bandeja, seleção de Releases estáveis/de teste e ausência de dados reais nas capturas.

O monitor usado estava em **100% de DPI**. O roteiro também rasteriza o modo compacto em [125%](compacto-125dpi.png) e [150%](compacto-150dpi.png) e o expandido em [125%](expandido-125dpi.png) e [150%](expandido-150dpi.png); isso verifica legibilidade das capturas, mas não substitui uma sessão Windows com essas escalas. A troca real de resolução e a exibição via RealVNC ainda dependem do ambiente de implantação.
