# Investigação da regressão SNMP 1.0.2

- A falha inicial da 1.0.1 foi temporária. O operador confirmou comunicação restabelecida e temperaturas iguais às da 1.0.0 em teste curto. A causa anterior ainda não foi identificada.
- Coletor, OIDs, armazenamento da comunidade e SharpSnmpLib não mudaram entre as tags.
- Agente UDP local recebeu GET SNMPv2c e devolveu três leituras válidas. O mesmo coletor passou na publicação em pasta, EXE único e EXE único ao lado das DLLs 1.0.0. Isso não reproduz o ambiente do servidor nem comprova a causa.
- O diagnóstico local agora mostra etapa, duração em ms, cadeia de tipos de exceção, código do socket quando houver e runtime. Mensagens de exceção e pacotes não são registrados para evitar vazamento da comunidade e de dados de infraestrutura.
- Pendente: validar o diagnóstico sanitizado no servidor se a falha voltar. A 1.0.2 não deve ser apresentada como correção da falha temporária sem evidência da causa.
- EXE diagnóstico 1.0.2 gerado localmente em `publish/diagnostic-1.0.2/BCThermal.exe` (SHA-256 `B5104ACA5D0860DC9599DACFFDA4FF3015E4D6AE708130683E3B7F801C272ABD`). Ainda não foi testado no servidor nem publicado.

## Gráficos 1.0.2 em andamento

- Documentação oficial LiveCharts2 2.2.0 consultada para eixo, marcadores, suavização e zoom; a versão da biblioteca permanece inalterada.
- Série expandida sem marcadores em trechos contínuos, com traço de 1,7 DIP e marcador em amostra isolada.
- Compacto com graduações intermediárias, horário intermediário quando couber, última temperatura e tooltip com sensor/data.
- Cobertura agrupa coletas quase simultâneas por intervalo esperado para não inflar percentual quando duas instâncias gravaram no mesmo período.
- Redução conserva extremos, primeiro e último ponto, e mantém segmentos separados. Quando lacunas demais excedem o orçamento visual, segmentos são omitidos sem conectar trechos indisponíveis.
- 44 testes automatizados passaram; LayoutQa executou. Ainda faltam refinamentos do dashboard, estatísticas, validação visual detalhada, ensaio do pacote final e teste do atualizador. Nenhuma Release 1.0.2 foi criada.
- O operador confirmou que a 1.0.1 voltou a operar. O dashboard 960×720 foi compactado para mostrar histórico, análise, ventoinhas e energia sem rolagem na captura local; 640×480 continua com rolagem.
- Estatísticas agora apresentam mínima, média, máxima e última leitura histórica. Cobertura separa registros esperados, armazenados, válidos e indisponíveis; uma única amostra não produz 100% de cobertura.
- Após esses ajustes, 44 testes passaram e LayoutQa executou. Permanecem a verificação do pacote final e a prova SNMP do aplicativo publicado; a pre-release ainda não foi criada.
