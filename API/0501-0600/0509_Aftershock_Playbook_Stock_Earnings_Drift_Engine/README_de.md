# Aftershock Playbook-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die **Aftershock Playbook**-Strategie wertet eine ungewöhnlich große Preisbewegung innerhalb einer einzelnen Kerze als Näherung für eine Gewinnüberraschung und folgt dem anschließenden Drift. Sie verwendet nur Marktkerzen und benötigt keinen externen Ergebnisdaten-Feed.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
jump := C-C[-1]
L := jump>ATR(AtrLength)*SurpriseThreshold
S := jump<-ATR(AtrLength)*SurpriseThreshold
X_L := jump<-ATR*AtrMultiplier
X_S := jump>ATR*AtrMultiplier
cooldown_scope := entries_and_signal_exits
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

Ein Kurssprung dient als dokumentierter Ersatz für eine Ergebnisüberraschung; kein externer Ergebniskalender wird eingelesen.

## Standardparameter

| Parameter | Standard |
|---|---|
| AtrMultiplier | 1.0 |
| AtrLength | 14 |
| SurpriseThreshold | 1.0 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/AftershockPlaybookStrategy.cs)
- [Python](PY/aftershock_playbook_stock_earnings_drift_engine_strategy.py)
