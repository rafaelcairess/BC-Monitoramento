# Publicação no GitHub

O projeto tem repositório Git independente. O remoto é `rafaelcairess/BC-Monitoramento`, a branch padrão é `main` e a versão 1.0.0 permanece marcada como pre-release até a validação no servidor do provedor.

## Verificações antes de tornar público

- Foram examinados os arquivos atuais e os blobs das sete revisões existentes antes da publicação inicial. Não foram encontrados IPs internos, comunidades SNMP literais, tokens ou chaves privadas.
- `publish/`, `dist/`, `bin/`, `obj/`, bancos SQLite, logs, `settings.json` e `community.dat` estão excluídos pelo `.gitignore`.
- O ZIP da Release contém apenas `BCThermal.exe` e nove DLLs; seu SHA-256 foi comparado com o anexo no GitHub.
- A [fotografia oficial](RECURSOS-E-IDENTIFICACAO.md) pertence à MikroTik. O responsável pelo projeto informou em 30/11/2026 que possui autorização para redistribuí-la publicamente; o documento dessa autorização não está no repositório.
- A aceitação em produção ainda depende do [checklist no servidor](validacao-servidor.md).

Não incluir configurações, credenciais ou dados reais da infraestrutura em futuros commits ou anexos de Release.
