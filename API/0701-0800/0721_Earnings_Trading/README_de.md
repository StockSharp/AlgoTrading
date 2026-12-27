# Earnings Trading — Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Zwei explizite UTC-Kalender eröffnen einmal je Zeitfenster und schließen ab Ausstiegsdatum; MaxValue deaktiviert das Fenster.

### Regeln und Formeln

Die Formeln legen bisher offene Details zu Bestätigung, Filtern, Menge und Ausstiegspriorität fest.

```text
entry_i = !previouslyEntered_i && EntryDate_i.Date<=OpenTime.Date<ExitDate_i.Date
exit_i = held slot i && OpenTime.Date>=ExitDate_i.Date
EntryDate_i.Date < ExitDate_i.Date; configured dates must be UTC
Direction = Long | Short; exit has priority; each configured slot enters at most once
```

C# und Python verarbeiten abgeschlossene Kerzen. `C/O/H/L/V` sind Schluss/Eröffnung/Hoch/Tief/Volumen; `A` ist der tatsächliche mittlere Einstiegspreis. Kreuzungen benötigen die vorige Beobachtung. Orders erreichen die volle Zielmenge aus der tatsächlichen Position. Absicherung wird am abgeschlossenen Schluss geprüft und als Marktorder gesendet; der Schwellenpreis ist nicht garantiert. Ausstiege haben Vorrang. Daten und Sitzungen verwenden UTC und OpenTime. Prozentwerte: `1 = 1%`.

### Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 d` |
| `EntryDate1` | `DateTime.MaxValue` |
| `ExitDate1` | `DateTime.MaxValue` |
| `EntryDate2` | `DateTime.MaxValue` |
| `ExitDate2` | `DateTime.MaxValue` |
| `Direction` | `Long` |
