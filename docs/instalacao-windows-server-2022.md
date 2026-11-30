# Instalação no Windows Server 2022

1. Extraia `BC-Monitoramento-1.0.0-win-x64.zip` em uma pasta estável acessível à conta do operador. Mantenha `BCThermal.exe` e todas as DLLs extraídas na mesma pasta. Não é necessário instalar o .NET nem conceder privilégios administrativos para executar o monitor.
2. Execute `BCThermal.exe`. A primeira abertura usa o modo SNMP real, sem credencial e sem leituras. Em **Configurações**, informe o endereço, a porta e a comunidade SNMP de leitura já autorizados. A comunidade é protegida com DPAPI para essa conta Windows. A simulação só é ativada se selecionada nessa janela.
3. Clique **Testar conexão**. Em **Configurações → Diagnóstico SNMP**, confira identidade, modelo, versão, OIDs, valores brutos e tipos. Compare as leituras com o equipamento antes de ajustar divisores de escala.
4. Se necessário, marque **Iniciar com o Windows**. A opção usa apenas o perfil do usuário atual; ao mover o executável, desmarque e marque novamente no novo local.
5. Siga o [checklist de validação no servidor](validacao-servidor.md) antes da aceitação em produção. O aplicativo faz apenas SNMP GET e funciona sem acesso à internet.

As configurações, o segredo protegido, os bancos de histórico e os logs são criados em `%LOCALAPPDATA%\BCThermal` na conta que executa o programa. Eles não fazem parte do ZIP.
