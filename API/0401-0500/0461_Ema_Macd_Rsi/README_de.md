# EMA MACD RSI-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategie, die den Trendfilter mit EMA, MACD-Kreuzungen und RSI-Niveaus kombiniert.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
MACD := EMA(C,12)-EMA(C,26); signal := EMA(MACD,9)
L := EMA(FastEmaLength)>EMA(SlowEmaLength) && cross_up(MACD,signal) && RsiBuyLevel<RSI(RsiLength)<70
S := EMA(FastEmaLength)<EMA(SlowEmaLength) && cross_down(MACD,signal) && 30<RSI(RsiLength)<RsiSellLevel
opposite_signal => reverse_full_position
opposite_signal && entry_cooldown => target=0
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 5 min |
| FastEmaLength | 50 |
| SlowEmaLength | 200 |
| RsiLength | 14 |
| RsiBuyLevel | 45 |
| RsiSellLevel | 55 |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/EmaMacdRsiStrategy.cs)
- [Python](PY/ema_macd_rsi_strategy.py)
