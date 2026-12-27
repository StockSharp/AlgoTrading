# Country Value Factor

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie handelt in C# und Python nach den folgenden Regeln abgeschlossener Kerzen.

## Handelsregeln

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L_entry / S_entry eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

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

Universe enthält IDs handelbarer Ländermarktinstrumente mit echten USD-Preisen. CapeHistoryFile nutzt PublishedAt,SecurityId,Cape: UTC im .NET-O-Format, positive CAPE-Werte und eindeutige Instrument/Publikations-Paare. CAPE stammt aus externen Länderdaten, nie aus synthetischen Kerzengewinnen. Je Umschichtung gilt die letzte Veröffentlichung bis OpenTime, bis eine neuere zulässig wird. Bei zu wenigen geeigneten Ländern wird die Allokation verschoben.

Ziele werden einmal je UTC-Monat nach synchronen abgeschlossenen Kerzen aller unterschiedlichen Instrumente fixiert. Native Mengenschritte und Mindestmengen gelten. Vollständige Schließungen umgehen MinTradeUsd, kleinere andere Anpassungen entfallen. Alle ausstehenden Orders werden vor dem Senden erfasst; Reduzierungen kommen vor Käufen, weitere Ausführungen gleichen Restziele ab. Nur Long-Allokation ohne separaten Stopp oder Gewinnziel.

## Standardparameter

| Parameter | Standardwert |
|---|---|
| `Universe` | `Array.Empty<string>()` |
| `CapeHistoryFile` | `(string)null` |
| `SelectionCount` | `1` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Quellcode

[C#](CS/CountryValueFactorStrategy.cs) | [Python](PY/country_value_factor_strategy.py)
