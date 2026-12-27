# SMC BB Ausbruch-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie kombiniert den Bollinger Bands-Ausbruch mit Smart Money Concepts-Swing-Wechseln. Eine Position wird eröffnet, wenn der Preis das Bollinger Band in Richtung eines Marktstrukturwechsels kreuzt. Optional erfordert der Einstieg eine Momentum-Kerze mit einem großen Körper. Positionen werden bei einer Rückkehr zum mittleren Band oder einem Ausbruch über aktuelle Order-Block-Niveaus geschlossen.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
BB := SMA(C,BbLength) +/- population_std(C,BbLength)*BbWidth
pivot_confirmation := SwingLength left_bars + SwingLength right_bars
structure := cross(C, last_confirmed_swing)
momentum := !IsMomentumFilterEnabled || abs(C-O)/(H-L) >= MomentumBodyPercent
L := cross_up(C,BB.upper) && structure=up && momentum
S := cross_down(C,BB.lower) && structure=down && momentum
bull_block := low(last_bear_candle_before_structure_break)
bear_block := high(last_bull_candle_before_structure_break)
X_L := C < BB.middle || C < bull_block
X_S := C > BB.middle || C > bear_block
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| BbLength | 34 |
| BbWidth | 2 |
| MomentumBodyPercent | 0.5 |
| CooldownBars | 10 |
| SwingLength | 2 |
| IsMomentumFilterEnabled | true |

## Quellcode

- [C#](CS/SmcBbBreakoutStrategy.cs)
- [Python](PY/smc_bb_breakout_strategy.py)
