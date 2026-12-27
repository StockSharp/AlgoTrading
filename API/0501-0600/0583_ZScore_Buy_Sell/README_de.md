# ZScore-Kauf/Verkauf-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie verwendet den Z-Score, um extreme Abweichungen vom gleitenden Durchschnitt zu erkennen.
Eine Position wird eröffnet, wenn der Z-Score einen Schwellenwert nach oben oder unten kreuzt, und eine Abkühlphase verhindert wiederholte Signale.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
z := (C-SMA(C,RollingWindow))/population_std(C,RollingWindow)
L := z<-ZThreshold && elapsed_bars_since_long>=CoolDown
S := z>ZThreshold && elapsed_bars_since_short>=CoolDown
population_std=0 => no_signal
opposite_eligible_signal => reverse_full_position
cooldown_clocks := separate_long_and_short
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 1 min |
| RollingWindow | 80 |
| ZThreshold | 2.8 |
| CoolDown | 5 |

## Quellcode

- [C#](CS/ZScoreBuySellStrategy.cs)
- [Python](PY/z_score_buy_sell_strategy.py)
