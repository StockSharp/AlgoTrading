# Estratégia Alpha RSI Breakout
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Usa SMA e RSI para capturar cruzamentos do RSI acima de um limiar quando o preço está acima da SMA. O trailing stop é ativado após o RSI atingir o nível de take-profit. Sai por stop loss do RSI, ao atingir o take-profit ou pelo trailing stop.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

RSI usa suavização Wilder. Saídas móveis manuais verificam fechamentos concluídos e enviam ordem a mercado após a vela. Momento e preço diferem de um stop intrabar.

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close > S => target +Volume
highClose = max(actualEntryFill, subsequent finished closes)
R < StopRsi => target 0
R >= TakeProfitRsi: if trailing disabled, target 0; otherwise arm the trailing exit
armed trailing and Close <= highClose*(1-TrailPercent/100) => target 0
manual exits are evaluated after finished candles; no intrabar stop execution is claimed
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `40` |
| `TakeProfitRsi` | `75` |
| `TrailPercent` | `1` |
| `IsTrailingEnabled` | `true` |
