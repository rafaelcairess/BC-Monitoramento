# Preparação para repositório privado

O projeto tem repositório Git local independente, sem remoto configurado. O commit da versão 1.0.0 pode ser enviado a um repositório **privado** após a revisão de acesso e a autorização para criar/configurar o remoto.

Antes do envio:

- Confirmar que `git status` está limpo e que o remoto escolhido é privado.
- Revisar os arquivos rastreados; `publish/`, `dist/`, `bin/`, `obj/`, `*.sqlite`, logs, `settings.json` e `community.dat` estão no `.gitignore`.
- Confirmar que nenhum endereço interno real, comunidade SNMP ou credencial foi incluído em código, documentação ou histórico de commits.
- Restringir o acesso à foto oficial do CCR1072 aos membros autorizados; os [direitos da imagem](RECURSOS-E-IDENTIFICACAO.md) são proprietários e não foi identificada licença aberta. Obter autorização da MikroTik antes de distribuição externa.
- Manter a versão marcada como candidata à implantação até completar o [checklist no servidor](validacao-servidor.md).

Nenhum remoto ou publicação no GitHub é criado automaticamente por esta preparação.
