# Bitcoin Exponentieller Gewinn-Strategie

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Die Strategie geht Long, wenn die schnelle EMA über die langsame EMA kreuzt. Die Positionsgröße wird aus einem Risikoprozentsatz des Kontoguthabens berechnet. Ausstiege erfolgen bei EMA-Kreuzung nach unten, Stop-Loss, Take-Profit oder Trailing-Stop.

## Handelsregeln

Die folgenden Formeln bestimmen Einstieg, Ausstieg und Positionsverwaltung. Parameternamen entsprechen den öffentlichen Einstellungen beider Implementierungen.

C, O, H, L und V bezeichnen Schluss, Eröffnung, Hoch, Tief und Volumen der abgeschlossenen Kerze. L / S eröffnen Long / Short; X_L / X_S schließen die jeweilige Position vollständig. E ist der tatsächliche mittlere Einstiegskurs.

```text
L := cross_up(EMA(FastLength),EMA(SlowLength)); S := false
equity := starting_equity+PnL
risk_budget := equity*RiskPercent/100
risk_per_unit := signal_C*RiskPercent/100
quantity := floor_step(min(risk_budget/risk_per_unit,MaxVolume))
X_L := EMA_cross_down || C<=E*(1-RiskPercent/100) || C>=E*(1+RiskPercent*RewardMultiplier/100) || C<=peak_close*(1-TrailingPercent/100)
```

## Daten und Ausführung

Signale verwenden abgeschlossene Kerzen und ausgebildete Historie. Die Ordermenge richtet sich nach tatsächlich ausgeführten Positionen; eine vollständige Umkehr schließt die bestehende Position ein. Mengenlimits und Volumenschritte des Instruments gelten.

## Standardparameter

| Parameter | Standard |
|---|---|
| FastLength | 9 |
| SlowLength | 21 |
| CandleType | 1 min |
| RiskPercent | 1 |
| RewardMultiplier | 2 |
| TrailingPercent | 0.5 |

## Quellcode

- [C#](CS/BitcoinExponentialProfitStrategy.cs)
- [Python](PY/bitcoin_exponential_profit_strategy.py)
