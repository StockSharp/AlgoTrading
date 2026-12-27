# Donchian Hurst Exponent

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
U,D=highest(H,DonchianPeriod),lowest(L,DonchianPeriod)
n=HurstPeriod; path=sum(abs(C[j]-C[j-1])); range=max(C)-min(C)
FDI=clamp(1+log(path/range)/log(2*(n-1)),1,2); Hproxy=2-FDI
FDI=1.5 if path=0 OR range=0; mid=(U[t-1]+D[t-1])/2

L_entry: Hproxy > HurstThreshold AND C > U[t-1]
S_entry: Hproxy > HurstThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = StopLossPercent %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `DonchianPeriod` | `20` |
| `HurstPeriod` | `100` |
| `HurstThreshold` | `0.5m` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/DonchianHurstStrategy.cs) | [Python](PY/donchian_hurst_strategy.py)
