# Regras permanentes do BC Monitoramento

- Seguir [DESIGN.md](DESIGN.md) nas alterações de interface. Nome visível do produto: BC Monitoramento; os identificadores internos BCThermal podem permanecer.

- Interface e documentação em português brasileiro; nomes de código em inglês.
- O aplicativo consulta o MikroTik somente por SNMP GET. Nunca adicionar SNMP SET, comandos administrativos, alteração de firewall, API MikroTik ou telemetria.
- Não inserir IPs internos reais, comunidades, senhas ou tokens no código, exemplos, logs ou repositório.
- O sensor principal é `board-temperature1` (Placa 1). Limiares padrão: atenção a partir de 39 °C e crítico a partir de 42 °C. Não usar esses limiares automaticamente para CPU ou Placa 2.
- Quando a leitura falhar ou ficar inválida, remover o valor principal da tela e indicar indisponibilidade.
- Os OIDs informados no escopo estão confirmados, mas a escala por SNMP precisa ser conferida no equipamento. Preservar valor bruto e tipo no diagnóstico.
- Simulação deve ser identificada explicitamente e não deve enviar pacotes ao equipamento.
- Manter coleta assíncrona, timeout, cancelamento e apenas uma consulta de monitoramento por vez.
- As temperaturas usam o intervalo padrão de 5 s. Hardware usa 15 s e gravação SQLite usa 30 s por padrão; os intervalos e a retenção são configuráveis. Consultas SNMP de temperatura e hardware permanecem sequenciais.
- Históricos reais e simulados ficam em arquivos separados; jamais gravar dados simulados no banco real nem converter ausência de leitura em zero.
- Não classificar PSU 2 em 0 V como falha sem evidência adicional. Preservar OID, tipo e valor bruto no diagnóstico.
- Tendências exigem amostras distribuídas e continuidade temporal. Não inferir causa específica, como falha do ar-condicionado, apenas pela temperatura.
- Gráficos de períodos longos devem reduzir pontos sem ligar trechos separados por falta de coleta. Animações devem parar fora da seção expandida ou com a janela minimizada.
- As apresentações compacta e expandida compartilham um único `MainViewModel` na mesma janela. Salvar e restaurar a geometria de cada modo separadamente; manter `Ver menos` acessível mesmo quando o painel precisa rolar.
- Configurações locais ficam em `%LOCALAPPDATA%\BCThermal`; comunidade SNMP protegida via DPAPI do usuário Windows.
- Antes de publicar alterações, compilar, executar testes e verificar que nenhum dado sensível entrou no Git.
- A publicação Windows x64 em `publish/win-x64` deve ser regenerada após alterações de código.
- Não criar repositório remoto ou publicar código sem autorização explícita.
