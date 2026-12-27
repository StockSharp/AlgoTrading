# ALMA Optimized-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie kombiniert eine Arnaud Legoux Moving Average mit einem langfristigen EMA, ADX, RSI und Bollinger-Bändern. Ein ATR-basierter Filter stellt ausreichende Volatilität sicher. Positionen verwenden ATR-Multiplikatoren für Stop-Loss und Take-Profit, mit einem optionalen zeitbasierten Ausstieg.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
volatility := ATR(AtrLength)/C>MinimumAtr
ALMA := Gaussian_weighted_average(oldest_to_newest,AlmaLength,offset=0.65,sigma=6)
L := volatility && C>EMA(EmaLength) && C>ALMA && RSI>30 && ADX>AdxLevel && C<BB.upper
S := volatility && cross_down(C,EMA(FastEmaLength))
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
ExitBars>0 && holding_bars>=ExitBars => target=0
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

ALMA-Gewichte laufen vom ältesten zum neuesten Kurs. MinimumAtr ist ATR/Kurs: 0.005 bedeutet 0.5%.

## Standardparameter

| Parameter | Standard |
|---|---|
| AlmaLength | 9 |
| EmaLength | 72 |
| CooldownBars | 7 |
| CandleType | 5 min |
| FastEmaLength | 20 |
| AtrLength | 14 |
| AdxLength | 10 |
| RsiLength | 14 |
| BbLength | 20 |
| BbMultiplier | 3 |
| MinimumAtr | 0.005 |
| AdxLevel | 30 |
| StopAtrMultiplier | 5 |
| TakeAtrMultiplier | 4 |
| ExitBars | 0 |

## Quellcode

- [C#](CS/AlmaOptimizedStrategy.cs)
- [Python](PY/alma_optimized_strategy.py)
