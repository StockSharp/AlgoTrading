# Bitcoin Intraday Seasonality

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
hour=UTC hour immediately after the completed candle close
budget=max(Portfolio.CurrentValue,0)
target=floor(budget/C/VolumeStep)*VolumeStep if hour in HoursLong else 0

L_entry: target-position > 0 AND abs(target-position)*C >= MinTradeUsd
S_entry: none
X_L: target = 0; full liquidation bypasses MinTradeUsd
X_S: none
```

HoursLong legt UTC-Stunden für jeden Handelstag fest. Maßgeblich ist die Stunde direkt nach dem tatsächlichen Kerzenschluss, ohne Wochentags- oder Erstwochenfilter. Mengen werden auf native Schritte abgerundet; vollständige Schließungen dürfen unter MinTradeUsd liegen. Portfolio.CurrentValue dient als Kapitalbasis.

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `HoursLong` | `new[] { 0, 1, 2, 3 }` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## Quellcode

[C#](CS/BitcoinIntradaySeasonalityStrategy.cs) | [Python](PY/bitcoin_intraday_seasonality_strategy.py)
