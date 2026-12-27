# Estratégia de Análise de Desempenho Diário
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Rastreia o desempenho por dia da semana e dia do mês enquanto opera mudanças de direção do SuperTrend.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

```text
A = WilderATR(AtrLength); basicU/L = (High+Low)/2 +/- AtrMultiplier*A
U = basicU if basicU < previousU or previousClose > previousU, else previousU
L = basicL if basicL > previousL or previousClose < previousL, else previousL
initial formed direction = bullish; initial formation alone does not trade
bearish -> bullish when Close > U: target +Volume
bullish -> bearish when Close < L: target -Volume
TradingView direction -1 means bullish, +1 bearish (downward sign change buys)
realizedGross = closedQuantity*(actualExitFill-weightedActualEntryFill)*positionSign
group gross price profit by UTC closing-fill weekday and day of month
fees, financing and contract multiplier are excluded; reset clears report totals
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `AtrLength` | `10` |
| `AtrMultiplier` | `3` |
