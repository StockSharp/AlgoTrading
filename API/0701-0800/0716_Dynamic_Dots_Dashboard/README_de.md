# Dynamic Dots Dashboard — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Kausal verschobene Ichimoku-Wolke und zwei verzögerungskompensierte EMAs stimmen ab; Mehrheit bestimmt Richtung und DashboardScore.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
mid(n) = (max(H,n)+min(L,n))/2
spanA = (mid(TenkanLength)+mid(KijunLength))/2
spanB = mid(SenkouLength); cloud uses spans from Displacement bars earlier
ZLEMA(n) = EMA(2*C-C[floor((n-1)/2)],n)
DashboardScore = cloudVote + sign(C-fastZLEMA) + sign(C-slowZLEMA)
direction = sign(DashboardScore); zero score holds position
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

Mittelwerte verwenden abgeschlossene Beobachtungen; EMA startet mit SMA. SD ist die Populationsabweichung, Regression verwendet Beobachtungsindizes. Höhere Intervalle benötigen vollständige Basisblöcke und behalten den letzten abgeschlossenen Wert. Pivots warten auf alle rechten Bestätigungsbalken.

Bei angeschlossenem Chart wird die Stimmenzahl zusätzlich in einem eigenen Bereich gezeichnet.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 min` |
| `TenkanLength` | `9` |
| `KijunLength` | `26` |
| `SenkouLength` | `52` |
| `Displacement` | `26` |
| `ZeroLagFastLength` | `10` |
| `ZeroLagSlowLength` | `30` |
