# Ema Grid Martingale Cooldown — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Zwei gleichzeitige EMA-Kreuzungen starten Long-Gitter; begrenzte Stufen ab letztem Kauf, optionale Martingale und Ausstieg über Mittel mit Pause.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
start = flat && simultaneous up-crosses of EMA pairs && barsSinceGridClose>CooldownBars
add = levels<MaxLevels && C<=lastActualBuy-GridStepPips*pip
pip = PipSize>0 ? PipSize : PriceStep
quantity = Volume*(IsMartingaleEnabled ? MartingaleMultiplier^levels : 1), bounded by MaxVolume and VolumeStep
exit = C>=actualWeightedAverage+ExitBufferPips*pip
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength1` | `9` |
| `SlowEmaLength1` | `21` |
| `FastEmaLength2` | `20` |
| `SlowEmaLength2` | `50` |
| `GridStepPips` | `100` |
| `PipSize` | `0` |
| `IsMartingaleEnabled` | `false` |
| `MartingaleMultiplier` | `2` |
| `MaxLevels` | `5` |
| `CooldownBars` | `10` |
| `ExitBufferPips` | `20` |
