# Recursos visuais e identificação SNMP

## Fotografia do CCR1072

- Arquivo local: `src/BCThermal/Assets/ccr1072-official.png` (PNG com canal alfa; a interface recorta apenas as margens transparentes ao exibir).
- Origem oficial: [página do CCR1072-1G-8S+](https://mikrotik.com/product/CCR1072-1G-8Splus), [imagem publicada pela MikroTik](https://cdn.mikrotik.com/web-assets/rb_images/1055_lg.png).
- SHA-256 do arquivo: `501095316DC4930CAEA34E4A079516A525D10B475DCFE2BFF01E27661DF08376`.
- Direitos: © MikroTik. A [política de marca](https://mikrotik.com/logo) identifica os recursos da marca como proprietários e não apresenta licença aberta para esta foto. O responsável pelo projeto informou em 30/11/2026 possuir autorização para redistribuição pública; o documento dessa autorização não está no repositório. A foto é apenas uma referência visual e não afirma que o equipamento conectado seja esse modelo.

O ícone `app.ico` foi criado para o BC Monitoramento, sem logotipo ou símbolo da MikroTik. O PNG de origem está em `src/BCThermal/Assets/app-icon-source.png`.

## Escalas observadas no CCR1072

No equipamento com RouterOS 6.49.21 long-term descrito pelo operador, os divisores confirmados em operação foram: CPU, Placa 1, Placa 2 e quatro ventoinhas **1**; consumo, tensão e corrente **10**. Os valores observados foram Placa 1 de 30 a 39 °C, CPU de 43 a 49 °C, Placa 2 de 28 a 36 °C, ventoinhas de 5.600 a 7.300 RPM e consumo de 63 a 65 W. São referências daquela instalação, não limites universais. Fonte 2 em 0 V e 0 A não indica defeito por si só. A versão 1.0.1 usa os divisores térmicos validados como padrão de novas instalações e preserva os divisores já salvos em `settings.json`.

## OIDs de identificação

| Campo | OID consultado por SNMP GET | Fonte |
| --- | --- | --- |
| Identidade real (`sysName`) | `1.3.6.1.2.1.1.5.0` | [Documentação SNMP da MikroTik](https://help.mikrotik.com/docs/spaces/ROS/pages/8978519/SNMP) |
| Modelo (`mtxrBoardName`) | `1.3.6.1.4.1.14988.1.1.7.9.0` | [MIKROTIK-MIB oficial](https://download.mikrotik.com/routeros/7.25.2/mikrotik.mib), ramo `mtxrSystem 9` |
| RouterOS (`mtxrLicVersion`) | `1.3.6.1.4.1.14988.1.1.4.4.0` | [MIKROTIK-MIB oficial](https://download.mikrotik.com/routeros/7.25.2/mikrotik.mib), ramo `mtxrLicense 4`, descrito como versão de software |

MIB consultado em 30/11/2026; SHA-256 `0732794B2BE96BB283F179434639DEBE4DF5C763A4C8067DE3AACCEA73D72910`. A disponibilidade desses campos depende do RouterOS instalado. Ausência de resposta é exibida como indisponível; `mtxrFirmwareVersion` descreve firmware e não é confundido com a versão do RouterOS. A identidade exibida vem de `sysName`, e o modelo retornado é comparado com `CCR1072-1G-8S+` sem substituir a identidade real.
