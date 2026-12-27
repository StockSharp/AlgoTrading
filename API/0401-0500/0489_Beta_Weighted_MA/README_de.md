# Beta-gewichtete MA-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Beta Weighted MA (BWMA)-Strategie verwendet eine Beta-Verteilung, um aktuelle Preise zu gewichten, und erzeugt einen gleitenden Durchschnitt, dessen Verzögerung und Glättung mit den Alpha- und Beta-Parametern angepasst werden können. Die Strategie eröffnet eine Long-Position, wenn der Kurs die BWMA nach oben kreuzt, und eine Short-Position, wenn er sie nach unten kreuzt.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
x[j] := (j+0.5)/Length
w[j] := x[j]^(Alpha-1)*(1-x[j])^(Beta-1)
BetaMA := sum(C[t-j]*w[j])/sum(w)
Alpha>0; Beta>0
L := cross_up(C,BetaMA)
S := cross_down(C,BetaMA)
opposite_signal => reverse_full_position
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| Length | 50 |
| Alpha | 3 |
| Beta | 3 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Quellcode

- [C#](CS/BetaWeightedMaStrategy.cs)
- [Python](PY/beta_weighted_ma_strategy.py)
