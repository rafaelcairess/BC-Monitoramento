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
- Configurações locais ficam em `%LOCALAPPDATA%\BCThermal`; comunidade SNMP protegida via DPAPI do usuário Windows.
- Antes de publicar alterações, compilar, executar testes e verificar que nenhum dado sensível entrou no Git.
- Não criar repositório remoto ou publicar código sem autorização explícita.
