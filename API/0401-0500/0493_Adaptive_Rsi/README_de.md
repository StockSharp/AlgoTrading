# Adaptive RSI-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die adaptive RSI-Strategie leitet einen Glättungskoeffizienten aus dem Relative Strength Index ab. Wenn der RSI vom neutralen Niveau 50 abweicht, erhöht sich der Koeffizient, sodass der adaptive RSI dem Kurs enger folgt. In der Nähe von 50 schrumpft der Koeffizient und die Kurve glättet sich. Eine Long-Position wird eröffnet, wenn der adaptive RSI nach oben dreht, während eine Short-Position eröffnet wird, wenn er nach unten dreht.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
a := abs(RSI(Length)-50)/50
A[first_formed_RSI] := C
A[t] := a*C[t]+(1-a)*A[t-1]
L := slope[t-1]<=0 && slope[t]>0
S := slope[t-1]>=0 && slope[t]<0
opposite_slope_signal => reverse_full_position
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| Length | 14 |
| CooldownBars | 15 |

## Quellcode

- [C#](CS/AdaptiveRsiStrategy.cs)
- [Python](PY/adaptive_rsi_strategy.py)
