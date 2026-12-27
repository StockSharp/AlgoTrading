# VWAP ADX Trend Strength

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
p = cumulative VWAP((H+L+C)/3,V)
a,+DI,-DI = ADX(AdxPeriod)

L_entry: a >= AdxThreshold AND +DI > -DI AND C > p
S_entry: a >= AdxThreshold AND +DI < -DI AND C < p
X_L: C <= p OR a < 0.8*AdxThreshold OR +DI < -DI
X_S: C >= p OR a < 0.8*AdxThreshold OR +DI > -DI
```

VWAP acumula preço típico × volume desde a inicialização, sem reinício diário. Com volume acumulado zero, o valor não está formado.

Novas entradas exigem posição zerada. Com posição aberta, a saída tem prioridade. Uma ordem a mercado ajusta a posição executada para +Volume, -Volume ou zero; uma ordem pendente impede outro envio.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`CooldownBars`

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = StopLossPercent %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/VwapWithAdxTrendStrengthStrategy.cs) | [Python](PY/vwap_adx_trend_strength_strategy.py)
