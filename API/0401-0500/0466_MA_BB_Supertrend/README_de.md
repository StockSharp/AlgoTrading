# MA + BB + SuperTrend-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie kombiniert einen gleitenden Durchschnitt-Crossover mit der SuperTrend-Bestätigung
und verwendet Bollinger Bands für Ausstiege. Eine Long-Position wird eröffnet, wenn die Signal-MA
die Basis-MA von unten kreuzt und der Preis über der SuperTrend-Linie liegt. Short-Positionen
werden beim umgekehrten Kreuzung unter einem bärischen SuperTrend eröffnet. Positionen werden
geschlossen, wenn der Preis das entfernte Bollinger Band berührt oder wenn der Preis den
SuperTrend in die entgegengesetzte Richtung kreuzt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
slow_length := round_away(FastMaLength*MaRatio)
L := cross_up(SMA(FastMaLength),SMA(slow_length)) && C>SuperTrend
S := cross_down(SMA(FastMaLength),SMA(slow_length)) && C<SuperTrend
X_L := H>=BB.upper || SuperTrend=bearish
X_S := L<=BB.lower || SuperTrend=bullish
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| FastMaLength | 89 |
| BbLength | 30 |
| SupertrendPeriod | 20 |
| SupertrendFactor | 4 |
| CooldownBars | 10 |
| MaRatio | 1.08 |
| BbWidth | 3 |

## Quellcode

- [C#](CS/MaBbSupertrendStrategy.cs)
- [Python](PY/ma_bb_supertrend_strategy.py)
