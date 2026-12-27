# Bayesian BBSMA Oszillator-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie schätzt die Wahrscheinlichkeit, dass die nächste Kerze nach oben oder unten ausbricht, mithilfe eines Bayesian-Modells, das auf Bollinger Bands und einem einfachen gleitenden Durchschnitt basiert. Eine optionale Bestätigung durch Bill Williams' Accelerator- und Alligator-Indikatoren kann Signale filtern. Wenn die Wahrscheinlichkeit eines Aufwärtsausbruchs den Schwellenwert überschreitet, wird ein Long-Trade eröffnet. Eine hohe Wahrscheinlichkeit eines Abwärtsausbruchs löst einen Short aus.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
levels := {BB.upper,BB.middle,SMA}
p_i := count(C>level_i)/(count(C>level_i)+count(C<level_i)), over BayesPeriod
sigma_up := product(p_i)/(product(p_i)+product(1-p_i)); sigma_down := inverse_odds
prime := sigma_up*sigma_down/(sigma_up*sigma_down+(1-sigma_up)*(1-sigma_down))
threshold := LowerThreshold/100
L/S := cross_up(sigma_up/down,threshold) || (cross_up(prime,threshold) && matching_probability_dominates)
IsBwConfirmationEnabled => matching_AO_AC_direction && O,C beyond shifted_SMMA_jaw
opposite_signal => reverse_full_position
undefined_denominator => no_signal
stop_loss := none; take_profit := none
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| CandleType | 5 min |
| BbSmaPeriod | 20 |
| BbStdDevMult | 2.5 |
| AoFast | 5 |
| AoSlow | 34 |
| AcFast | 5 |
| SmaPeriod | 20 |
| BayesPeriod | 20 |
| LowerThreshold | 15 |
| JawLength | 13 |
| IsBwConfirmationEnabled | false |

## Quellcode

- [C#](CS/BayesianBbsmaOscillatorStrategy.cs)
- [Python](PY/bayesian_bbsma_oscillator_strategy.py)
