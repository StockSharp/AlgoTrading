# Adaptive Bollinger Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
a=ATR(AtrPeriod); fast=a >= cumulative mean(formed a)
B=Bollinger(C,MinBollingerPeriod,MaxBollingerDeviation) if fast
B=Bollinger(C,MaxBollingerPeriod,MinBollingerDeviation) otherwise

L_entry: C > B.upper
S_entry: C < B.lower
X_L: C <= B.middle
X_S: C >= B.middle
```

Novas entradas exigem posição zerada. Com posição aberta, a saída tem prioridade. Uma ordem a mercado ajusta a posição executada para +Volume, -Volume ou zero; uma ordem pendente impede outro envio.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`CooldownBars`

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = 1 %
TP = 2 %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `MinBollingerPeriod` | `10` |
| `MaxBollingerPeriod` | `30` |
| `MinBollingerDeviation` | `1.5m` |
| `MaxBollingerDeviation` | `2.5m` |
| `AtrPeriod` | `14` |
| `CooldownBars` | `6` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/AdaptiveBollingerBreakoutStrategy.cs) | [Python](PY/adaptive_bollinger_breakout_strategy.py)
