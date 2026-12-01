# Atualização pelo PowerShell

Para atualizar a instalação informada pelo operador em `C:\Outros\BCThermal` para a pré-release 1.0.2, execute o atualizador local pela mesma conta Windows que usa o monitor:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "C:\Outros\BCThermal\Atualizar-BC.ps1" -InstallDir "C:\Outros\BCThermal" -Version 1.0.2
```

Se `Atualizar-BC.ps1` não estiver nessa pasta, extraia-o do ZIP da Release para `C:\Outros` e substitua apenas o caminho após `-File`. As instruções abaixo da 1.0.1 permanecem como referência histórica.

O `Atualizar-BC.ps1` acompanha o ZIP da versão 1.0.1 e pode ser executado com Windows PowerShell 5.1, pela mesma conta e sessão Windows que executam o monitor. Não exige Git, SDK ou token. A instalação pode ser identificada pelo processo, pela pasta do script ou dentro de `C:\Outros`; use `-InstallDir` se houver ambiguidade.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Atualizar-BC.ps1 -InstallDir "C:\Outros\BC-Monitoramento" -Version 1.0.1
```

O caminho acima é um exemplo. Substitua pela subpasta real da instalação. Por padrão, o script considera somente Releases estáveis. Use `-IncludePrerelease` para incluir versões de teste ou `-Version 1.0.1` para selecionar esta pré-release. `-Yes` dispensa a confirmação em uma execução não interativa; se houver várias instalações, `-InstallDir` continua obrigatório.

O script consulta a API pública do repositório, valida nome, arquitetura, URL e SHA-256 informado na Release, examina o ZIP antes da extração e baixa somente por HTTPS nos hosts permitidos do GitHub. O checksum detecta corrupção ou troca do arquivo, mas não substitui assinatura digital nem protege contra comprometimento do próprio repositório. O script não executa conteúdo baixado. A operação termina se não conseguir encerrar a instância de forma cooperativa. Para a versão 1.0.0, sem canal local, solicita o fechamento normal da janela; se isso não for possível, encerre manualmente e repita o comando.

Antes da troca, o script copia a pasta de instalação para uma pasta irmã `.BC-Monitoramento-backup-...`. Depois de instalar, inicia o novo EXE, confere se permanece aberto e verifica a versão. Se o aplicativo não estava em execução, encerra a instância de teste. Em caso de falha após a troca, tenta restaurar os arquivos e reabrir a versão anterior quando ela estava aberta. O caminho do backup é mostrado ao final e deve ser mantido até a validação no servidor.

Os dados em `%LOCALAPPDATA%\BCThermal` não são movidos nem apagados. Eles incluem `settings.json`, `community.dat` protegido por DPAPI, histórico real e simulado, posições e logs. Execute sempre com a mesma conta para preservar o acesso à comunidade protegida. O script não executa migração SQLite; se uma versão futura introduzir uma, o rollback precisará contemplar o esquema do banco.

## Rollback manual

1. No menu da bandeja, selecione **Encerrar aplicativo**. Se ele não responder, suspenda a atualização e investigue antes de copiar arquivos.
2. Copie os arquivos da pasta `.BC-Monitoramento-backup-...` informada pelo script para a pasta específica de instalação, substituindo os arquivos da versão nova.
3. Execute `BCThermal.exe` pela mesma conta Windows. Confira versão, comunicação SNMP, histórico e configurações. Não copie nem descriptografe `community.dat`.

Para verificar a sintaxe e as regras de seleção/ZIP em desenvolvimento:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\TestUpdater.ps1 -Executable .\publish\win-x64\BCThermal.exe
```
