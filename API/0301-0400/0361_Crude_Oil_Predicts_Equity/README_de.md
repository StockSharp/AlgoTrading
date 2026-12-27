# Crude Oil Predicts Equity

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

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

Security ist das handelbare Aktieninstrument, OilSecurityId der Öl-Signalstrom und CashEtfSecurityId der defensive handelbare ETF. Echte Öl-, Aktien- und ETF-Daten mit USD-Preisen und Mengenmetadaten sind nötig. IDs dürfen übereinstimmen und werden nur einmal abonniert. Gleichbleibende oder fallende Ölpreise wählen den defensiven ETF. Monatliche Rotation nach vollständiger Historie, ohne zusätzlichen Aktien-SMA-Filter.

Ziele werden einmal je UTC-Monat nach synchronen abgeschlossenen Kerzen aller unterschiedlichen Instrumente fixiert. Native Mengenschritte und Mindestmengen gelten. Vollständige Schließungen umgehen MinTradeUsd, kleinere andere Anpassungen entfallen. Alle ausstehenden Orders werden vor dem Senden erfasst; Reduzierungen kommen vor Käufen, weitere Ausführungen gleichen Restziele ab. Nur Long-Allokation ohne separaten Stopp oder Gewinnziel.

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `OilSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `CashEtfSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `Lookback` | `20` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Quellcode

[C#](CS/CrudeOilPredictsEquityStrategy.cs) | [Python](PY/crude_oil_predicts_equity_strategy.py)
