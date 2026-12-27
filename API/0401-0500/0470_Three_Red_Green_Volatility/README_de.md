# Drei-Rote / Drei-Grüne-Strategie mit ATR-Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Eröffnet eine Long-Position nach drei aufeinanderfolgenden bärischen Kerzen, wenn der ATR über seinem 30-Perioden-SMA liegt. Steigt nach drei bullischen Kerzen aus oder wenn die maximale Handelsdauer erreicht ist.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := consecutive_red_candles>=3 && (AtrPeriod=0 || ATR(AtrPeriod)>SMA(ATR,30))
S := false
X_L := observed_holding_bars>=MaxTradeDuration || (IsGreenExitEnabled && consecutive_green_candles>=3)
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| MaxTradeDuration | 20 |
| AtrPeriod | 14 |
| CooldownBars | 12 |
| IsGreenExitEnabled | true |

## Quellcode

- [C#](CS/ThreeRedGreenVolatilityStrategy.cs)
- [Python](PY/three_red_green_volatility_strategy.py)
