# BTC-Trading-Roboter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Ausbruch-Strategie auf Basis des Donchian-Kanals. Eröffnet eine Long-Position, wenn der Preis das obere Band überschreitet, und eine Short-Position, wenn der Preis unter das untere Band fällt. Ein Trailing-Stop und ein Take-Profit werden als Prozentsätze des aktuellen Preises berechnet.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
channel := prior BarsN candles, excluding current
session := UTC StartHour-EndHour, including overnight ranges
L := session && C>channel.high
S := session && C<channel.low
stop := E +/- StopLossPercent%
take := E +/- TakeProfitPercent%
trail := favorable_peak +/- TrailingPercent%
protection_scope := all_hours
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| StopLossPercent | 3 |
| TakeProfitPercent | 5 |
| CandleType | 1 min |
| BarsN | 20 |
| TrailingPercent | 2 |
| StartHour | 0 |
| EndHour | 24 |

## Quellcode

- [C#](CS/BtcTradingRobotStrategy.cs)
- [Python](PY/btc_trading_robot_strategy.py)
