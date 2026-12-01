# Histórico de versões

## 1.0.2 — candidata a pré-release

- Gráficos com linhas finas, escalas e legendas de sensores e limites da Placa 1; o compacto mostra graduações e horário intermediário quando há espaço.
- Estatísticas do período selecionado e cobertura com deduplicação de coletas próximas, indicação de leituras indisponíveis e aviso de amostra insuficiente.
- Redução visual preserva extremos, primeira e última leitura e lacunas; o dashboard 960 × 720 acomoda ventoinhas e energia na captura local.
- Diagnóstico SNMP sanitizado informa etapa, duração em milissegundos, causas internas e código de socket. A comunicação da 1.0.1 voltou a funcionar; a causa da falha temporária permanece desconhecida.
- O monitor abre na janela compacta mesmo após uso do modo barra; o cabeçalho compacto tem apenas o X, que oculta o aplicativo na bandeja sem interromper a coleta.
- A faixa azul do cabeçalho compacto usa alinhamento a pixels e cantos retos no Windows 11 para manter a borda superior uniforme.

## 1.0.1 — 01/12/2026 (pré-release)

- Gráfico compacto com escala térmica e tempo proporcionais, horários, limites, extremos e tooltip. Gráfico expandido com estatísticas, cobertura e indicação de lacunas.
- Coleta e gravação de histórico com tentativas de recuperação e diagnóstico de atrasos; análise térmica limitada a amostras recentes e suficientemente contínuas.
- Foto do CCR1072 ampliada, modo barra, integração com a bandeja e instância única com restauração da janela.
- Publicação Windows x64 em um executável autocontido e atualizador PowerShell com validação SHA-256, backup e rollback.
- Escalas padrão de CPU, Placa 1 e Placa 2 ajustadas para divisor 1 em instalações novas, conforme observação no CCR1072. Configurações existentes permanecem preservadas.

**Estado:** os novos comportamentos ainda exigem validação no Windows Server 2022 do provedor. A causa da lacuna observada entre 00h04 e 00h17 não foi confirmada sem registros do servidor.

## 1.0.0 — 30/11/2026

- Identificação real por SNMP (`sysName`), com modelo e versão do RouterOS quando retornados pelo equipamento.
- Monitor compacto e painel expandido com histórico, análise térmica, ventoinhas e diagnóstico SNMP em Configurações.
- Simulação identificada e armazenada separadamente; opção individual de iniciar com o Windows.
- Instalação nova em modo SNMP real; falhas de comunicação não ativam a simulação.
- Interface final simplificada, com indicadores de tendência exibidos somente quando há amostras suficientes.
- Publicação autocontida Windows x64 e pacote de distribuição sem dados locais.

**Estado:** candidata à implantação. A comunicação SNMP real e a escala dos sensores ainda exigem validação no servidor do provedor.
