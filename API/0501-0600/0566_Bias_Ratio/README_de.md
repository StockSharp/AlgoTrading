# Bias-Ratio-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Bias-Ratio-Strategie handelt Ausbrüche basierend auf der Preisabweichung von langfristigen gleitenden Durchschnitten. Sie vergleicht den Schlusskurs sowohl mit einem exponentiellen gleitenden Durchschnitt (EMA) als auch mit einem einfachen gleitenden Durchschnitt (SMA). Eine Long-Position wird eröffnet, wenn der Preis die EMA um ein bestimmtes Verhältnis übersteigt, und eine Short-Position, wenn der Preis um dasselbe Verhältnis unter die SMA fällt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := C/EMA(MaPeriod)>=1+BiasThreshold
S := C/SMA(MaPeriod)<=1-BiasThreshold
BiasThreshold := raw_ratio
opposite_signal => reverse_full_position
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 1 min |
| MaPeriod | 200 |
| BiasThreshold | 0.025 |

## Quellcode

- [C#](CS/BiasRatioStrategy.cs)
- [Python](PY/bias_ratio_strategy.py)
