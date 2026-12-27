# Estrategia Diaria de Bollinger Band
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Estrategia que opera rompimientos de las Bollinger Bands diarias usando un filtro de tendencia y dimensionamiento de posición basado en ATR.

La tabla define el contrato ejecutable común de C# y Python. Se conservan valores numéricos publicados; los ausentes de la descripción original son decisiones explícitas de implementación. Las reglas precisan cálculos y momentos de ejecución ambiguos.

## Reglas de cálculo y ejecución

Los indicadores avanzan solo con velas terminadas. Las órdenes cubren toda la diferencia entre el objetivo y la posición realmente ejecutada, esperando a que termine la orden anterior. C# y Python aplican las mismas reglas.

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

## Parámetros y valores predeterminados

| Parámetro | Valor predeterminado |
|---|---|
| `CandleType` | `1 Days` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AtrLength` | `14` |
| `AccountCapital` | `100000` |
| `RiskPercent` | `1` |
| `AtrRiskMultiplier` | `2` |
