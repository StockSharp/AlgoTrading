# Daily Bollinger Band Strategy
[Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Strategy that trades daily Bollinger Band breakouts using a trend filter and ATR-based position sizing.

The table is the executable parameter contract shared by C# and Python. Published numerical defaults are preserved; values absent from the original description are explicit implementation choices. The rules below define ambiguous calculations and execution timing.

## Calculation and execution rules

Indicators advance only on finished candles. Signal orders use the full difference between the target quantity and the actually filled position, and wait for the previous order to finish. C# and Python implement the same rules.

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

## Parameters and defaults

| Parameter | Default |
|---|---|
| `CandleType` | `1 Days` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AtrLength` | `14` |
| `AccountCapital` | `100000` |
| `RiskPercent` | `1` |
| `AtrRiskMultiplier` | `2` |
