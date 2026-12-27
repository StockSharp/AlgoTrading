# Williams R Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
w = Williams %R(WilliamsRPeriod); m = C[t]-C[t-MomentumPeriod]
mu = SMA(m,MomentumPeriod)

L_entry: w < WilliamsROversold AND m > mu
S_entry: w > WilliamsROverbought AND m <= mu
X_L: w > -50
X_S: w < -50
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
| `WilliamsRPeriod` | `14` |
| `MomentumPeriod` | `14` |
| `WilliamsROversold` | `-80m` |
| `WilliamsROverbought` | `-20m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/WilliamsPercentRWithMomentumStrategy.cs) | [Python](PY/williams_percent_r_with_momentum_strategy.py)
