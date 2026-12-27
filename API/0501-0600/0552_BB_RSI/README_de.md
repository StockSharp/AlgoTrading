# BB + RSI-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie kauft, wenn der Kurs unterhalb der unteren Bollinger Band schließt und der RSI unter dem Kaufniveau liegt. Die Position wird geschlossen, wenn der RSI über das Ausstiegsniveau steigt oder wenn der Kurs vom Höchststand um den angegebenen Trailing-Schritt-Prozentsatz fällt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := C<BB.lower && RSI<RsiBuyLevel
S := false
X_L := RSI>RsiExitLevel || C<=peak_close*(1-TrailingStep/100)
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 5 min |
| BbPeriod | 20 |
| BbDeviation | 1.5 |
| RsiPeriod | 13 |
| RsiBuyLevel | 48 |
| RsiExitLevel | 52 |
| TrailingStep | 2 |

## Quellcode

- [C#](CS/BbRsiStrategy.cs)
- [Python](PY/bb_rsi_strategy.py)
