# Validação no servidor Windows

1. Copie a pasta `publish\win-x64` completa para o Windows Server 2022 e execute `BCThermal.exe` com a conta do operador. O aplicativo abre em simulação para evitar consultas acidentais.
2. Em Configurações, informe o IP real do CCR1072, porta 161 e a comunidade SNMP de leitura já existente. Não modifique o equipamento. Desative a simulação.
3. Clique **Testar conexão**. Se falhar, confira rede, IP de origem, ACL da comunidade e timeout com a equipe responsável. Não altere regras ou serviços automaticamente.
4. Compare o valor bruto e o interpretado de Placa 1 com `/system health gauges print` e os OIDs de `/system health gauges print oid`. Verifique CPU e Placa 2 em **Ver mais**. Ajuste cada divisor de escala em Configurações, caso necessário.
5. Confirme os estados verde (<39 °C), amarelo (39–<42 °C) e vermelho (≥42 °C) conforme os limites escolhidos. Uma consulta sem resposta deve mostrar cinza e retirar a temperatura atual da tela.
6. Confirme o intervalo de atualização, o botão **Sempre no topo**, o redimensionamento e a legibilidade por RealVNC.
7. Verifique `%LOCALAPPDATA%\BCThermal` para preferências, segredo DPAPI e log. O segredo fica vinculado à conta Windows; configure a comunidade novamente se executar com outra conta.

O aplicativo faz apenas SNMP GET dos OIDs prioritários. Não há SNMP SET nem acesso à API MikroTik.
