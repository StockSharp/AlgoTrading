# Bitcoin Intraday Seasonality

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
hour=UTC hour immediately after the completed candle close
budget=max(Portfolio.CurrentValue,0)
target=floor(budget/C/VolumeStep)*VolumeStep if hour in HoursLong else 0

L_entry: target-position > 0 AND abs(target-position)*C >= MinTradeUsd
S_entry: none
X_L: target = 0; full liquidation bypasses MinTradeUsd
X_S: none
```

HoursLong lista horas UTC de todos os dias de negociação. A decisão usa a hora imediatamente após o fechamento real da vela, sem filtro de dia da semana ou primeira semana. O volume é arredondado ao lote nativo; a liquidação total pode ficar abaixo de MinTradeUsd. Portfolio.CurrentValue é a base de capital.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `HoursLong` | `new[] { 0, 1, 2, 3 }` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## Código-fonte

[C#](CS/BitcoinIntradaySeasonalityStrategy.cs) | [Python](PY/bitcoin_intraday_seasonality_strategy.py)
