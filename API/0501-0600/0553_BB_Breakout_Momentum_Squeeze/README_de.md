# BB-Breakout-Momentum-Squeeze-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die BB Breakout Momentum Squeeze Strategie kombiniert einen Bollinger-Breakout-Oszillator mit einem Volatilitäts-Squeeze-Filter. Der Squeeze wird erkannt, wenn die Bollinger Bands die Keltner Channels nach außen verlassen, was eine potenzielle Expansion signalisiert. Ein Long-Trade entsteht, wenn der bullische Breakout-Oszillator während dieser Expansion über den Schwellenwert kreuzt, während ein Short-Trade den bearischen Kreuzung verwendet. Die Stops basieren auf einem ATR-Band und ein Risiko-Ertrag-Ziel vervollständigt die Ausstiegslogik.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
bull := 100*SMA(max(C-BB.upper,0))/SMA(abs(C-BB.upper))
bear := 100*SMA(max(BB.lower-C,0))/SMA(abs(BB.lower-C))
squeeze_off := squeeze_BB.upper>KC.upper || squeeze_BB.lower<KC.lower
KC := EMA(C,SqueezeLength) +/- ATR(SqueezeLength)*KcMultiplier
L/S := position=0 && squeeze_off && cross_up(bull/bear,Threshold)
long_stop := SMA(C-ATR*AtrMultiplier,3)[entry]
short_stop := SMA(C+ATR*AtrMultiplier,3)[entry]
take := E +/- abs(E-stop)*RrRatio
stop_or_take => target=0
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 5 min |
| BbLength | 14 |
| BbMultiplier | 1.0 |
| Threshold | 50 |
| SqueezeLength | 20 |
| SqueezeBbMultiplier | 2.0 |
| KcMultiplier | 2.0 |
| AtrLength | 30 |
| AtrMultiplier | 1.4 |
| RrRatio | 1.5 |

## Quellcode

- [C#](CS/BbBreakoutMomentumSqueezeStrategy.cs)
- [Python](PY/bb_breakout_momentum_squeeze_strategy.py)
