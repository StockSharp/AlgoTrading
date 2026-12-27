# Стратегия Daily Bollinger Band
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует пробои дневных полос Боллинджера, используя трендовый фильтр и расчёт объёма на основе ATR.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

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

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Days` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AtrLength` | `14` |
| `AccountCapital` | `100000` |
| `RiskPercent` | `1` |
| `AtrRiskMultiplier` | `2` |
