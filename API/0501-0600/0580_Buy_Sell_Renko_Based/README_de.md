# Buy Sell Renko Based
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Erzeugt Renko-Steine aus abgeschlossenen Basisschlusskursen. Die Steingröße des aktuellen Intervalls ist die **vorherige vollständig gebildete Wilder-ATR**, ohne die zukünftige Spanne der aktuellen Kerze zu verwenden. Der erste geeignete Schluss setzt den Anker; erst nach einem ganzen Stein wird gehandelt.

Fortsetzung verlangt einen ganzen Stein vom letzten Renko-Schluss. Die Umkehr einer bestehenden Richtung verlangt zwei; weitere vollständige Steine setzen an der Umkehr an. Große Bewegungen können mehrere Steine bilden, berechnet in konstanter Zeit. Die Größe wird zwischen Basisintervallen aktualisiert; unvollständige Strecken ändern die Richtung nicht.

Fertige Aufwärtssteine setzen `+Volume`, Abwärtssteine `−Volume`. Eine Gegenrichtung handelt die volle Differenz zur tatsächlich ausgeführten Position. Die Farbe der Quellkerze allein löst keinen Einstieg oder Wechsel aus. Es gibt keine Gewinnziel- oder Schutzstopporders; das entgegengesetzte fertige Renko-Signal schließt und dreht die Position.

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `AtrLength` | `10` |
| `CandleType` | `00:01:00` |
