# Buy The Dips Trend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Nach vollständiger EMA-Bildung setzt ein strikter Aufwärtskreuz der schnellen über die langsame EMA `+Volume`, ein Abwärtskreuz `−Volume`. Vorherige Gleichheit ist zulässig, aktuelle Gleichheit löst nichts aus. Standard sind EMA 50/200 auf Minutenschlüssen. Ein Signal dreht die gesamte tatsächlich ausgeführte Gegenposition.

Native `TakeProfitPercent`- und `StopLossPercent`-Absicherung basiert auf tatsächlichen Einstiegsausführungen und schließt per Marketorder; null schaltet die jeweilige Absicherung ab. Sie kann zwischen Signalkerzen ausführen. Nach einem Schutzausstieg bleibt die Strategie flach bis zu einem neuen EMA-Kreuz; dieselbe EMA-Reihenfolge allein bewirkt keinen Wiedereinstieg.

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `FastEmaPeriod` | `50` |
| `SlowEmaPeriod` | `200` |
| `TakeProfitPercent` | `0.7` |
| `StopLossPercent` | `2` |
| `CandleType` | `00:01:00` |
