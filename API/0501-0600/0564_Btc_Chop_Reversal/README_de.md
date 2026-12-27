# BTC Chop Reversal-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Diese Strategie handelt kurzfristige Umkehrungen bei BTC, wenn der Preis ATR-Bänder testet und sich der Momentum verschiebt, unter Verwendung von EMA, ATR, RSI, MACD-Histogramm und einem Volumen-Spike-Filter.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
histogram := MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
sell_pressure := H=L ? 0 : V*(H-C)/(H-L)
L := L<EMA-ATR*AtrMultiplier && RSI<RsiOversold && histogram>histogram[-1] && C>O && sell_pressure<=SMA(V,VolumeLength)*SellSpikeMultiplier
S := H>EMA+ATR*AtrMultiplier && RSI>RsiOverbought && histogram<histogram[-1] && C<O
native_local_take := TakeProfitPercent% of actual_entry
native_local_stop := StopLossPercent% of actual_entry
protection_order := market(full_actual_position)
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

Verkaufsdruck wird aus Kerzen mit V*(H-C)/(H-L) geschätzt, nicht aus einem externen Orderfluss.

## Standardparameter

| Parameter | Standard |
|---|---|
| EmaPeriod | 23 |
| AtrLength | 55 |
| AtrMultiplier | 4.4 |
| RsiLength | 9 |
| RsiOverbought | 68 |
| RsiOversold | 28 |
| MacdFast | 14 |
| MacdSlow | 44 |
| MacdSignal | 3 |
| TakeProfitPercent | 0.75 |
| StopLossPercent | 0.4 |
| CandleType | 5 min |
| VolumeLength | 16 |
| SellSpikeMultiplier | 1.5 |

## Quellcode

- [C#](CS/BtcChopReversalStrategy.cs)
- [Python](PY/btc_chop_reversal_strategy.py)
