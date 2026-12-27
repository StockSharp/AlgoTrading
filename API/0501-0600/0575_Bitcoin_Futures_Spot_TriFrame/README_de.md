# Bitcoin Futures–Spot Tri-Frame
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Handelt den Future anhand des Rohspreads `F − S` gegenüber einem anderen `SpotSecurity` mit derselben Kurswährung. `Security` ist der Future; beide abgeschlossenen Kerzenströme sind erforderlich. UTC-Eröffnungen müssen genau übereinstimmen; fehlende Kurse werden nicht fortgeschrieben.

Jedes der drei Intervalle berechnet Mittelwert und Populationsstandardabweichung über `Length` Werte einschließlich des zuletzt abgeschlossenen Spreads. Zweites und drittes Intervall müssen größer und ganzzahlige Vielfache des Basisintervalls sein. Ein höheres Intervall wird nur mit allen Basispaaren und passender Endgrenze abgeschlossen. Zwischen Abschlüssen bleibt sein letzter fertiger Z-Score bestehen; unvollständige Intervalle erzeugen keine Signale.

Drei Werte strikt über `ZThreshold` setzen die Zielposition auf `+Volume`, drei unter `−ZThreshold` auf `−Volume`. Sonst wird keine neue Richtung gewählt. Eine Umkehr handelt die volle Differenz zur tatsächlich ausgeführten Position. `HoldDays` schließt den Rest nach Kalendertagen seit der ersten Einstiegsausführung. Optionale native `TakeProfitPercent` und `StopLossPercent` beziehen sich auf tatsächliche Futures-Ausführungen; null deaktiviert den jeweiligen Schutz.

Die Haltedauer wird auch bei ausbleibenden Kassakursen anhand abgeschlossener Futures-Kerzen geprüft. Die Ausstiegskerze darf nicht erneut eröffnen; native Schutzausstiege verwenden Marktorders.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `ZThreshold` | `1` |
| `SecondTimeFrame` | `00:05:00` |
| `ThirdTimeFrame` | `00:15:00` |
| `HoldDays` | `5` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |
| `CandleType` | `00:01:00` |
