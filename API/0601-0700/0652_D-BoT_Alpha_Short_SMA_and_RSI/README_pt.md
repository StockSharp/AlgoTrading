# Estratégia D-BoT Alpha Short SMA e RSI
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia vendida que vende quando o RSI cruza acima de um limiar enquanto o preço permanece abaixo de uma média móvel simples. Um trailing stop acompanha novos mínimos e as posições são fechadas se o RSI atingir os níveis de stop ou take-profit.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

RSI usa suavização Wilder. Saídas móveis manuais verificam fechamentos concluídos e enviam ordem a mercado após a vela. Momento e preço diferem de um stop intrabar.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close < S => target -Volume
lowClose = min(actualEntryFill, subsequent finished closes)
held short: R >= StopRsi OR R <= TakeProfitRsi OR Close >= lowClose*(1+TrailPercent/100) => target 0
the trailing level follows finished closes; this is a market exit after bar completion
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `80` |
| `TakeProfitRsi` | `30` |
| `TrailPercent` | `1` |
