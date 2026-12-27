# Übernacht-Stimmungsanomalie-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

## Handelsregeln

```text
L: SessionClose <= close_time < SessionClose + CandleType AND published_sentiment > EntryThreshold
X_L: next_session_date AND close_time >= SessionOpen; target = Volume
PublishedAt <= actual_candle_close; actual_candle_close - PublishedAt <= MaxAge; Sentiment in [-1, 1]
```

`C_d[-n]` ist der Schluss n beobachtete Tagessitzungen vor C_d. Rangfolgen nutzen nur frühere Tage. `crosses above/below` vergleicht aktuelle und vorherige ausgebildete Werte; Gleichheit allein ist keine Kreuzung.

## Standardparameter

| Parameter | Standard |
|---|---|
| `EntryThreshold` | `0.4` |
| `CandleType` | `4 h` |
| `SignalHistoryFile` | `null` — Erforderlicher Pfad |
| `MaxAge` | `1 d` |
| `SessionOpen` | `9 h` |
| `SessionClose` | `16 h` |

## Daten und Ausführung

```csv
PublishedAt,SecurityId,Sentiment
```

SignalHistoryFile ist mit folgender CSV-Kopfzeile erforderlich. Sentiment liegt in [-1,1], PublishedAt nutzt UTC .NET O; doppelte Publikation/Instrument-Paare werden abgelehnt. Beim Sitzungsschluss gilt nur der letzte bereits veröffentlichte Wert bis zum tatsächlichen Kerzenschluss, höchstens MaxAge alt. Über EntryThreshold wird einmal je Datum gekauft; die tatsächliche Position wird an der ersten abgeschlossenen Kerze nach SessionOpen eines späteren Werktags geschlossen. Freitagspositionen können über das Wochenende bleiben. Kein separater Stopp oder Gewinnziel.

[C#](CS/OvernightSentimentAnomalyStrategy.cs) · [Python](PY/overnight_sentiment_anomaly_strategy.py)

Dies sind ausführbare Regeln, keine Renditezusage. Kalendertests datieren vollständige archivierte BTC/TON-Kerzen um und prüfen Mechanik; sie belegen keine historischen Aktien-, Fonds-, Währungs-, Rohstoff- oder Ereignisrenditen.
