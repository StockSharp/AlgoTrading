# Adaptive RSI Volume Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
w=clamp(ATR(AtrPeriod)/max(0.02*C,1),0,1)
r=RSI(MaxRsiPeriod)+(RSI(MinRsiPeriod)-RSI(MaxRsiPeriod))*w
active=V >= 0.9*SMA(V,VolumeLookback)

L_entry: active AND r <= 45-5*w
S_entry: active AND r >= 55+5*w
X_L: r >= 52
X_S: r <= 48
```

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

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
| `MinRsiPeriod` | `10` |
| `MaxRsiPeriod` | `20` |
| `AtrPeriod` | `14` |
| `VolumeLookback` | `20` |
| `CooldownBars` | `8` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/AdaptiveRsiVolumeStrategy.cs) | [Python](PY/adaptive_rsi_volume_strategy.py)
