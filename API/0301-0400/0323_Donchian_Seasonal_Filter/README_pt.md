# Donchian Seasonal Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
U,D = highest(H,DonchianPeriod), lowest(L,DonchianPeriod)
r[y,m] = 100*(Close[y,m]/Open[y,m]-1)
season = mean(r[y,m]) for currentYear-SeasonalDataCount <= y < currentYear
ready = count(r[y,m]) >= MinimumSeasonalSamples; mid=(U[t-1]+D[t-1])/2

L_entry: ready AND season > SeasonalThreshold AND C > U[t-1]
S_entry: ready AND season < -SeasonalThreshold AND C < D[t-1]
X_L: C < mid
X_S: C > mid
```

SeasonalityHistoryFile usa o cabeçalho CSV SecurityId,Month,Open,Close; Month tem formato yyyy-MM. Preços devem ser positivos e cada instrumento/mês único. A média usa apenas o mesmo mês de anos anteriores dentro de SeasonalDataCount; o ano atual e os futuros são excluídos. MinimumSeasonalSamples é dois por padrão. Não há tabela fixa de pontuações mensais.

Novas entradas exigem posição zerada. Com posição aberta, a saída tem prioridade. Uma ordem a mercado ajusta a posição executada para +Volume, -Volume ou zero; uma ordem pendente impede outro envio.

Após uma ordem de sinal, SignalCooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`SignalCooldownBars`

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = 2 %
TP = 2 %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `DonchianPeriod` | `20` |
| `SeasonalThreshold` | `0.5m` |
| `SeasonalDataCount` | `5` |
| `SignalCooldownBars` | `12` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SeasonalityHistoryFile` | `(string)null` |
| `MinimumSeasonalSamples` | `2` |

## Código-fonte

[C#](CS/DonchianSeasonalStrategy.cs) | [Python](PY/donchian_seasonal_filter_strategy.py)
