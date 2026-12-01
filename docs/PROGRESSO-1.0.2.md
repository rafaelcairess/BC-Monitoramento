# Investigação da regressão SNMP 1.0.2

- A 1.0.1 falha no Windows Server 2022 do provedor; a 1.0.0 funcionava. A causa ainda não foi identificada.
- Coletor, OIDs, armazenamento da comunidade e SharpSnmpLib não mudaram entre as tags.
- Agente UDP local recebeu GET SNMPv2c e devolveu três leituras válidas. O mesmo coletor passou na publicação em pasta, EXE único e EXE único ao lado das DLLs 1.0.0. Isso não reproduz o ambiente do servidor nem comprova a causa.
- O diagnóstico local agora mostra etapa, duração em ms, cadeia de tipos de exceção, código do socket quando houver e runtime. Mensagens de exceção e pacotes não são registrados para evitar vazamento da comunidade e de dados de infraestrutura.
- Pendente: verificar o diagnóstico sanitizado no servidor, contexto da conta Windows, rota UDP e retorno da resposta; comparar o aplicativo completo após atualização. A 1.0.2 não deve ser publicada como correção antes dessa evidência.
- EXE diagnóstico 1.0.2 gerado localmente em `publish/diagnostic-1.0.2/BCThermal.exe` (SHA-256 `B5104ACA5D0860DC9599DACFFDA4FF3015E4D6AE708130683E3B7F801C272ABD`). Ainda não foi testado no servidor nem publicado.
