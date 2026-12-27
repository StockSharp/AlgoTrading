# Tägliche Bollinger Band-Strategie
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategie, die tägliche Bollinger Band-Ausbrüche mit einem Trendfilter und ATR-basierter Positionsgröße handelt.

Die Tabelle definiert den gemeinsamen ausführbaren Parametervertrag von C# und Python. Veröffentlichte Zahlenwerte bleiben erhalten; ursprünglich nicht genannte Werte sind ausdrückliche Implementierungsentscheidungen. Die Regeln präzisieren mehrdeutige Berechnungen und Ausführungszeitpunkte.

## Berechnungs- und Ausführungsregeln

Indikatoren werden nur mit abgeschlossenen Kerzen fortgeschrieben. Signalorders handeln die volle Differenz zwischen Zielmenge und tatsächlich ausgeführter Position und warten auf das Ende der vorherigen Order. C# und Python verwenden dieselben Regeln.

```text
M = SMA(Close,BollingerLength); U/L = M +/- BollingerMultiplier*populationSD(Close)
A = WilderATR(AtrLength)
flat: previousClose <= previousU and Close > U AND M,U,L all increase => long
flat: previousClose >= previousL and Close < L AND M,U,L all decrease => short
riskBudget = AccountCapital*RiskPercent/100
quantity = floor(min(riskBudget/(A*AtrRiskMultiplier), Security.MaxVolume)/VolumeStep)*VolumeStep
skip quantities below Security.MinVolume
held long: previousClose >= previousM and Close < M => full close
held short: previousClose <= previousM and Close > M => full close
ATR controls entry sizing; no independent ATR stop is submitted
```

## Parameter und Standardwerte

| Parameter | Standardwert |
|---|---|
| `CandleType` | `1 Days` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AtrLength` | `14` |
| `AccountCapital` | `100000` |
| `RiskPercent` | `1` |
| `AtrRiskMultiplier` | `2` |
