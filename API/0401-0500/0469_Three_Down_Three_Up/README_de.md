# Three Down Three Up-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie kauft nach einer bestimmten Anzahl aufeinanderfolgender negativer Schlusskurse und schließt die Position nach einer Reihe positiver Schlusskurse. Ein optionaler EMA-Filter erlaubt Einstiege nur, wenn der Preis über dem gleitenden Durchschnitt liegt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := consecutive_falling_closes>=BuyTrigger && (!IsEmaFilterEnabled || C>EMA(EmaLength))
S := false
X_L := consecutive_rising_closes>=SellTrigger
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 30 min |
| BuyTrigger | 3 |
| SellTrigger | 3 |
| EmaLength | 200 |
| CooldownBars | 12 |
| IsEmaFilterEnabled | true |

## Quellcode

- [C#](CS/ThreeDownThreeUpStrategy.cs)
- [Python](PY/three_down_three_up_strategy.py)
