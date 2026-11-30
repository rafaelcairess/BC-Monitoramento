# Checklist de validação no servidor Windows

Execute com a conta Windows que operará o monitor. Registre data, versão do aplicativo, versão do RouterOS, responsável e resultado de cada item. **A instalação ainda não está aprovada para produção:** comunicação SNMP real e escala dos sensores dependem das verificações abaixo.

## Instalação e identificação

- [ ] Extrair **todo** o conteúdo de `BC-Monitoramento-1.0.0-win-x64.zip` em uma pasta estável no Windows Server 2022 x64; executar `BCThermal.exe`. Confirmar ícone próprio, foto local do CCR1072 no painel expandido e modo SNMP real, sem leitura nem comunidade na instalação nova.
- [ ] Em Configurações, informar IP, porta e comunidade de leitura existentes; manter a simulação desativada. Se a simulação for ativada explicitamente para treinamento, conferir o aviso **SIMULAÇÃO** em ambos os modos. Não alterar serviços, permissões ou configuração do MikroTik por este roteiro.
- [ ] Confirmar que o nome exibido corresponde ao `sysName` real (`1.3.6.1.2.1.1.5.0`). Conferir modelo `mtxrBoardName` e versão `mtxrLicVersion` em **Configurações → Diagnóstico SNMP**. Se algum OID não existir, registrar indisponibilidade; não inferir modelo ou versão pela fotografia.
- [ ] Se o modelo for diferente de `CCR1072-1G-8S+` ou faltarem sensores esperados, conferir o aviso de compatibilidade e interromper a aceitação até revisar os OIDs aplicáveis.

## Leituras e falhas

- [ ] Usar **Testar conexão**; comparar OID, tipo, valor bruto e interpretado da Placa 1 com `/system health gauges print` e `/system health gauges print oid` no equipamento. Confirmar o divisor térmico antes de considerar o valor confiável.
- [ ] Conferir também CPU, Placa 2, quatro ventoinhas, consumo e tensão/corrente de Fonte 1 e Fonte 2. Confirmar os divisores de cada grupo. Fonte 2 em 0 V não indica falha por si só.
- [ ] Validar estados normal, atenção e crítico com os limites configurados. Testar timeout, resposta parcial e sensor ausente com a equipe responsável: temperatura inválida deve sair da tela, o estado deve indicar indisponibilidade e o diagnóstico deve preservar bruto/tipo/erro.
- [ ] Observar uma perda de comunicação e a reconexão autorizadas. Conferir **Desconectado**, idade da última leitura, remoção de dados atuais e retorno das leituras sem reiniciar o aplicativo. Não desligar ou modificar o MikroTik para provocar o teste sem autorização operacional.
- [ ] Copiar o relatório em **Configurações → Diagnóstico SNMP** e confirmar que contém última tentativa, última resposta válida, OIDs, tipos, valores brutos, divisores e erros, sem a comunidade SNMP.

## Operação continuada

- [ ] Manter o aplicativo aberto durante um turno completo de operação e registrar memória, CPU, atualização das leituras e eventuais entradas em `%LOCALAPPDATA%\BCThermal\errors.log`. A verificação automatizada curta de simulação não substitui este ensaio no servidor.
- [ ] Confirmar gravações e consulta do histórico SQLite após horas de operação, encerramento e reinicialização. `history.sqlite` e `history-simulation.sqlite` devem continuar separados; ausência de leitura deve permanecer nula.
- [ ] Testar compactar/expandir, posição e dimensões independentes, minimização das animações, diferentes escalas DPI e leitura por RealVNC.
- [ ] Se desejado, ativar **Iniciar com o Windows**. Sair e entrar novamente com a mesma conta; conferir abertura automática sem elevação. Desativar e verificar remoção da entrada em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- [ ] Confirmar que `community.dat` permanece protegido pela conta Windows via DPAPI. Ao trocar de conta, cadastrar novamente a comunidade; não copiar credenciais em texto.

O aplicativo realiza somente SNMP GET. A liberação para produção exige evidência das leituras reais, da escala e do comportamento continuado no servidor.
