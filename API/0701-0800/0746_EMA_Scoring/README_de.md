# EMA Scoring — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Drei EMA-Ordnungen und drei Steigungen ergeben −6…+6; Kreuzung von +4/−4 eröffnet oder dreht die volle Zielmenge.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
E1=EMA(C,EmaLength1); E2=EMA(C,EmaLength2); E3=EMA(C,EmaLength3)
score = sign(E1-E2)+sign(E1-E3)+sign(E2-E3)
      +sign(E1-priorE1)+sign(E2-priorE2)+sign(E3-priorE3)
long = crosses score upward through ScoreThreshold
short = crosses score downward through -ScoreThreshold
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `EmaLength1` | `21` |
| `EmaLength2` | `50` |
| `EmaLength3` | `100` |
| `ScoreThreshold` | `4` |
