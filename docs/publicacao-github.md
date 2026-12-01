# Publicação no GitHub

O projeto tem repositório Git independente. O remoto é `rafaelcairess/BC-Monitoramento` e a branch padrão é `main`. A Release 1.0.0 foi preservada. A 1.0.1 é publicada inicialmente como pre-release até validar os novos comportamentos no servidor.

## Verificações antes de tornar público

- Foram examinados os arquivos atuais e os blobs das sete revisões existentes antes da publicação inicial. Não foram encontrados IPs internos, comunidades SNMP literais, tokens ou chaves privadas.
- `publish/`, `dist/`, `bin/`, `obj/`, bancos SQLite, logs, `settings.json` e `community.dat` estão excluídos pelo `.gitignore`.
- O ZIP da Release 1.0.0 contém `BCThermal.exe` e nove DLLs; seu SHA-256 foi comparado com o anexo no GitHub. O ZIP 1.0.1 contém somente o EXE autocontido, o atualizador e um guia curto, sem bancos, logs, configurações ou credenciais.
- A [fotografia oficial](RECURSOS-E-IDENTIFICACAO.md) pertence à MikroTik. O responsável pelo projeto informou em 30/11/2026 que possui autorização para redistribuí-la publicamente; o documento dessa autorização não está no repositório.
- A coleta SNMP real e os divisores do CCR1072 foram informados pelo operador. A aceitação das mudanças 1.0.1 ainda depende do [checklist no servidor](validacao-servidor.md).

Não incluir configurações, credenciais ou dados reais da infraestrutura em futuros commits ou anexos de Release.
