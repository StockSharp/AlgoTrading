# Fortgeschrittene EMA-Kreuzungs-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie geht long, wenn ein kurzfristiger EMA einen langfristigen EMA nach oben kreuzt, während Signale mit normalisiertem ATR, ADX-Trendstärke und einer SuperTrend-Richtungsprüfung gefiltert werden. Stop-Loss- und Take-Profit-Niveaus passen sich basierend auf der USD-Stärke an, die aus einem 50-Perioden-EMA abgeleitet wird.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
bull_regime := C>=EMA(RegimeEmaLength)
nATR := 100*ATR(AtrLength)/C
threshold := bull_regime ? BullAtrThreshold : BearAtrThreshold
L := cross_up(EMA(EmaShortLength),EMA(EmaLongLength)) && C>SuperTrend && nATR>threshold
S := false
stop := E*(1-entry_regime_stop_percent/100)
take := E*(1+entry_regime_take_percent/100)
X_L := C<=stop || C>=take || (holding_bars>=MinimumHoldBars && (opposite_EMA_cross || ADX>AdxHighLevel))
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| EmaShortLength | 8 |
| EmaLongLength | 20 |
| AdxPeriod | 14 |
| AdxHighLevel | 20 |
| CooldownBars | 10 |
| AtrLength | 14 |
| SupertrendLength | 10 |
| SupertrendMultiplier | 3 |
| RegimeEmaLength | 50 |
| BullAtrThreshold | 0.1 |
| BearAtrThreshold | 0.2 |
| MinimumHoldBars | 3 |
| BullStopPercent | 1 |
| BullTakePercent | 2 |
| BearStopPercent | 2 |
| BearTakePercent | 3 |

## Quellcode

- [C#](CS/AdvancedEmaCrossStrategy.cs)
- [Python](PY/advanced_ema_cross_strategy.py)
