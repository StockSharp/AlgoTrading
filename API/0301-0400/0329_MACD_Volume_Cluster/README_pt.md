# MACD Volume Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
h=MACD(FastMacdPeriod,SlowMacdPeriod)-EMA(MACD,MacdSignalPeriod)
spike=V > SMA(V,VolumePeriod)+VolumeDeviationFactor*SD(V,VolumePeriod)

L_entry: h > 0 AND spike
S_entry: h < 0 AND spike
X_L: h < 0
X_S: h > 0
```

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = 1 %
TP = 2 %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `FastMacdPeriod` | `12` |
| `SlowMacdPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `VolumePeriod` | `20` |
| `VolumeDeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/MacdVolumeClusterStrategy.cs) | [Python](PY/macd_volume_cluster_strategy.py)
