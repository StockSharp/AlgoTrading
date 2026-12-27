# Datenchart-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Sammelt Preisverschiebungsproben über einen konfigurierbaren Zeitraum und normalisiert sie per ATR oder Prozent für die Streuungsanalyse.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Nur neue abgeschlossene Kerzen aktualisieren Ergebnisse. Unfertige, doppelte oder ältere Eingaben lassen den Zustand unverändert. C# und Python berechnen gleich; das Modul registriert keine Handelsorders.

```text
displacement = Close[i] - Close[i-DisplacementPeriod]
Normalization=Percent: sample = 100*(Close[i]/Close[i-DisplacementPeriod]-1)
Normalization=Absolute: sample = displacement/WilderATR(AtrLength)[i]
Absolute denotes ATR multiples, not a raw quote-currency displacement
skip unformed windows, zero price denominators and zero ATR
retain only MaxSamples latest normalized samples in chronological order
SampleCount/GetSample expose scatter-analysis inputs; no orders
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Minutes` |
| `DisplacementPeriod` | `20` |
| `AtrLength` | `14` |
| `MaxSamples` | `500` |
| `Normalization` | `UnitTypes.Percent` |
