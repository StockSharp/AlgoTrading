# Estratégia CCI MACD

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Combina cruzamentos do CCI com um filtro MACD e bandas EMA/ATR para operar na direção da tendência.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
cross_up(x, y) = x_previous <= y_previous && x > y
cross_down(x, y) = x_previous >= y_previous && x < y
CCI = typical_price_CCI(CciLength)
MACD = EMA(close, MacdFast) - EMA(close, MacdSlow)
fast = EMA(close, EmaFastLength); slow = EMA(close, EmaSlowLength)
ATR = Wilder_ATR(AtrLength)
cross_up(CCI, 0) && MACD > 0 && close > fast && close > slow && close < fast + AtrMultiplier * ATR -> target = +Volume
cross_down(CCI, 0) && MACD < 0 && close < fast && close < slow && close > fast - AtrMultiplier * ATR -> target = -Volume
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CciLength` | `20` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `EmaFastLength` | `125` |
| `EmaSlowLength` | `750` |
| `AtrLength` | `14` |
| `AtrMultiplier` | `2` |
| `CandleType` | `00:01:00` |
