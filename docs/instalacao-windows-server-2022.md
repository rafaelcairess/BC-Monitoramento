# Instalação no Windows Server 2022

1. Extraia `BC-Monitoramento-1.0.1-win-x64.zip` em uma pasta estável acessível à conta do operador. `BCThermal.exe` é um executável único autocontido; não é necessário instalar o .NET nem conceder privilégios administrativos para executar o monitor.
2. Execute `BCThermal.exe`. A primeira abertura usa o modo SNMP real, sem credencial e sem leituras. Em **Configurações**, informe o endereço, a porta e a comunidade SNMP de leitura já autorizados. A comunidade é protegida com DPAPI para essa conta Windows. A simulação só é ativada se selecionada nessa janela.
3. Clique **Testar conexão**. Em **Configurações → Diagnóstico SNMP**, confira identidade, modelo, versão, OIDs, valores brutos e tipos. Compare as leituras com o equipamento antes de ajustar divisores de escala.
4. Se necessário, marque **Iniciar com o Windows**. A opção usa apenas o perfil do usuário atual; ao mover o executável, desmarque e marque novamente no novo local.
5. O X oculta o aplicativo na bandeja; use **Encerrar aplicativo** no menu da bandeja para sair de fato. Uma segunda execução reabre a janela existente. A coleta continua sem internet; somente a verificação manual de versões e o atualizador consultam o GitHub.
6. Para atualizar, execute `Atualizar-BC.ps1` com a mesma conta Windows. A versão 1.0.1 é pré-release e exige `-Version 1.0.1` ou `-IncludePrerelease`. Consulte [o guia do atualizador](atualizador.md) e siga o [checklist de validação no servidor](validacao-servidor.md).

As configurações, o segredo protegido, os bancos de histórico e os logs são criados em `%LOCALAPPDATA%\BCThermal` na conta que executa o programa. Eles não fazem parte do ZIP.
