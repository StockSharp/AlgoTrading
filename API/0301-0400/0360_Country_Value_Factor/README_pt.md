# Country Value Factor

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
asofCape[s]=latest published positive CAPE at or before candle OpenTime
selected=lowest SelectionCount asofCape; equal scores ordered by SecurityId
budget=max(Portfolio.CurrentValue,0)/SelectionCount
target[s]=floor(budget/C[s]/VolumeStep[s])*VolumeStep[s] if selected else 0

L_entry: monthly synchronized closed candles; long-only selected countries
S_entry: none
X_L: target[s] = 0 for countries leaving selection
X_S: none
```

Universe contém IDs negociáveis dos mercados nacionais e exige preços reais em USD. CapeHistoryFile usa PublishedAt,SecurityId,Cape com UTC .NET O, CAPE positivo e pares instrumento/publicação únicos. CAPE vem de dados externos, nunca de lucros sintéticos calculados de velas. Cada rebalanceamento usa a última publicação não posterior a OpenTime e a mantém até outra elegível. Países elegíveis insuficientes adiam a alocação.

Os alvos são fixados uma vez por mês UTC após todos os instrumentos distintos concluírem velas do mesmo instante. Passos e mínimos nativos são respeitados. A liquidação ignora MinTradeUsd; outros ajustes menores são omitidos. Todas as ordens pendentes são registradas antes do envio; reduções precedem compras e execuções posteriores completam o alvo. A alocação é apenas comprada, sem stop ou alvo separados.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `Universe` | `Array.Empty<string>()` |
| `CapeHistoryFile` | `(string)null` |
| `SelectionCount` | `1` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Código-fonte

[C#](CS/CountryValueFactorStrategy.cs) | [Python](PY/country_value_factor_strategy.py)
