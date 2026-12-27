# Direção de Rompimento de Bollinger

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Opera rompimentos de Bollinger Bands filtrados por RSI. A direção pode ser comprado, vendido ou ambos. Usa stop loss e take profit fixos baseados na relação risco/recompensa.

## Regras de cálculo e execução

As janelas incluem a vela atual concluída. O desvio é populacional; ATR e RSI indicados usam suavização Wilder. Cruzamentos comparam valores anteriores e atuais das duas séries.

```text
allowed(side) = TradeDirection == null || TradeDirection == side
bands = SMA(close, BollingerLength) +/- BollingerMultiplier * population_STD(close, BollingerLength)
rsi = Wilder_RSI(close, RsiLength)
flat && close > upper && rsi > RsiMidline && allowed(Buy) -> target = +Volume
flat && close < lower && rsi < RsiMidline && allowed(Sell) -> target = -Volume
distance = actual_average_entry * StopLossPercent / 100
stop = actual_average_entry - side * distance
profit = actual_average_entry + side * distance * RewardRiskRatio
long_exit = next_low <= stop || next_high >= profit
short_exit = next_high >= stop || next_low <= profit
```

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

Níveis protetores usam execuções reais de entrada. High/low de velas posteriores concluídas verificam níveis e enviam fechamento total a mercado após a vela; stop tem prioridade se ambos forem atingidos.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `RsiLength` | `14` |
| `RsiMidline` | `50` |
| `StopLossPercent` | `1` |
| `RewardRiskRatio` | `2` |
| `TradeDirection` | `null` |
| `CandleType` | `00:01:00` |
