# Stochastic RSI SuperTrend-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
rsi = RSI(C, RsiLength); raw = 100 * (rsi - min(rsi, StochLength)) / (max(rsi, StochLength) - min(rsi, StochLength)); flat_range => raw = 50
K = SMA(raw, KLength); D = SMA(K, DLength); ema = EMA(C, EmaLength); ST = SuperTrend(SupertrendLength, SupertrendMultiplier)
L: IsLongEnabled AND C > ema AND ST.up AND K < 20 AND K crosses above D
S: IsShortEnabled AND C < ema AND NOT ST.up AND K > 80 AND K crosses below D
X_L: K > 80 AND K crosses below D; X_S: K < 20 AND K crosses above D; exits take priority
```

Neue abgeschlossene Kerzen werden nach vollständigem Aufwärmen ausgewertet. SMA und Populationsstandardabweichung enthalten den aktuellen Schluss; EMA beginnt mit SMA, ATR/RSI nutzen Wilder. Orders bringen die tatsächliche Position auf +Volume, -Volume oder null. Doppelte Zeitstempel und offene Orders erzeugen keine Doppelaufträge.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

Nach einer Signalorder blockiert CooldownBars neue Einstiege für diese Anzahl nachfolgender ausgebildeter Werte. Signalausstiege und nativer Schutz bleiben während der Pause aktiv.

Ein separater Stopp oder ein Gewinnziel ist nicht eingerichtet; die angegebenen Ausstiegssignale schließen die Position vollständig am Markt.

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `CandleType` | `30 min` |
| `RsiLength` | `14` |
| `EmaLength` | `50` |
| `SupertrendLength` | `11` |
| `SupertrendMultiplier` | `2.0` |
| `CooldownBars` | `10` |
| `StochLength` | `14` |
| `KLength` | `3` |
| `DLength` | `3` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |

## Daten und Ausführung

[C#](CS/StochRsiSupertrendStrategy.cs) · [Python](PY/stoch_rsi_supertrend_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
