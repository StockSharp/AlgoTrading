# MACD Adaptive Histogram

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
h = MACD(FastPeriod, SlowPeriod) - EMA(MACD, SignalPeriod)
mu = SMA(h, HistogramAvgPeriod); sigma = SD(h, HistogramAvgPeriod)

L_entry: sigma > 0 AND h > 0 AND h >= mu + StdDevMultiplier*sigma
S_entry: sigma > 0 AND h < 0 AND h <= mu - StdDevMultiplier*sigma
X_L: h <= mu
X_S: h >= mu
```

Novas entradas exigem posição zerada. Com posição aberta, a saída tem prioridade. Uma ordem a mercado ajusta a posição executada para +Volume, -Volume ou zero; uma ordem pendente impede outro envio.

Após uma ordem de sinal, a pausa bloqueia entradas e saídas por sinal pelo número configurado de amostras formadas seguintes. A proteção nativa permanece ativa.

`CooldownBars`

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = StopLossPercent %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `FastPeriod` | `12` |
| `SlowPeriod` | `26` |
| `SignalPeriod` | `9` |
| `HistogramAvgPeriod` | `20` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `16` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Código-fonte

[C#](CS/MacdAdaptiveHistogramStrategy.cs) | [Python](PY/macd_adaptive_histogram_strategy.py)
