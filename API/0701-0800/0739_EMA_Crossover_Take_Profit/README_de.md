# EMA Crossover Take Profit — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

EMA20/50-Kreuzungen, EMA200 als Referenz; vier Ziele aus Signalspanne ab Ausführung und 3%-Stopp. Vollständiger Ausstieg.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
entry = EMA20/EMA50 crossover; reference = EMA(C,ReferenceEmaLength)
range = signalHigh-signalLow; target_i = A+sign(position)*range*TargetMultiplier_i
exit = any target reached || adverse A*StopLossPercent/100
CandleDirection = sign(EMA20-EMA50)
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

Abgeschlossene Kerzen werden bei schneller EMA ≥ langsamer EMA grün, andernfalls rot gefärbt.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `20` |
| `SlowEmaLength` | `50` |
| `ReferenceEmaLength` | `200` |
| `TargetMultiplier1` | `1` |
| `TargetMultiplier2` | `2` |
| `TargetMultiplier3` | `3` |
| `TargetMultiplier4` | `4` |
| `StopLossPercent` | `3` |
