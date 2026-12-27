# Crude Oil Predicts Equity

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

```text
m=OilClose[t]/OilClose[t-Lookback]-1 over completed oil-role candles
selected=Security if m>0 else CashEtfSecurityId
budget=max(Portfolio.CurrentValue,0)
target[selected]=floor(budget/C[selected]/VolumeStep[selected])*VolumeStep[selected]
target[other roles]=0

L_entry: once per UTC month after Lookback+1 synchronized closed candles
S_entry: none
X_L: liquidate the outgoing equity/cash ETF holding
X_S: none
```

Security — торгуемый инструмент акций, OilSecurityId — поток нефтяного сигнала, CashEtfSecurityId — защитный торгуемый ETF. Настройте реальные данные нефти, акций и ETF с ценами в USD и метаданными объёма. Идентификаторы могут совпадать, подписка тогда создаётся один раз. Равная или падающая цена нефти выбирает защитный ETF. Ротация выполняется раз в месяц после полного периода расчёта, без дополнительного фильтра SMA акций.

Цели фиксируются раз в месяц UTC после завершения свечей всех разных инструментов с одинаковым временем. Учитываются шаг и минимальный объём инструмента. Полное закрытие обходит MinTradeUsd, меньшие прочие корректировки пропускаются. Все ожидающие заявки учитываются до отправки; сначала идут сокращения, затем покупки, а последующие исполнения доводят остаток до цели. Портфель содержит только длинные позиции; отдельного стоп-лосса и тейк-профита нет.

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `OilSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `CashEtfSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `Lookback` | `20` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Исходный код

[C#](CS/CrudeOilPredictsEquityStrategy.cs) | [Python](PY/crude_oil_predicts_equity_strategy.py)
