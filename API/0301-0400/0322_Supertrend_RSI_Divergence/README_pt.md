# Supertrend RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
s = Supertrend(SupertrendPeriod,SupertrendMultiplier); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C > s AND r < 60
S_entry: div < 0 AND C < s AND r > 40
X_L: C < s OR r >= 60
X_S: C > s OR r <= 40
```

A divergência compara duas janelas anteriores disjuntas de DivergenceLookback velas, sem a vela atual. Uma mínima menor com oscilador maior nessa mínima é altista; uma máxima maior com oscilador menor é baixista. Empates usam o extremo anterior; a divergência altista tem prioridade.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = 1 %
TP = 2 %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `SupertrendPeriod` | `10` |
| `SupertrendMultiplier` | `3.0m` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Código-fonte

[C#](CS/SupertrendRsiDivergenceStrategy.cs) | [Python](PY/supertrend_rsi_divergence_strategy.py)
