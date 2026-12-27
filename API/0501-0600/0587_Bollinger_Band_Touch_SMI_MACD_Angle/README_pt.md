# Bollinger Band Touch with SMI and MACD Angle Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia só compra, usando bandas Bollinger com a vela atual e ângulos do SMI real e do histograma MACD. Em `SmiLength`, `D = close − (maior high + menor low) / 2`, `R = maior high − menor low`. Ambos passam duas vezes por EMA de `SmiSignalLength`; SMI é `200 × D suavizado / R suavizado`, ou zero para intervalo zero. Histograma MACD é `EMA(MacdFast) − EMA(MacdSlow)` menos sua `EMA(MacdSignal)`.

Cada ângulo é `atan(atual − anterior) × 180 / pi`. Sem posição, fechamento na banda inferior ou abaixo, `0 < ângulo SMI < SmiAngleThreshold` e `0 < ângulo histograma < MacdAngleThreshold` compram. Fechar na banda superior ou acima encerra toda a compra. Todas as janelas e valores anteriores devem estar prontos. O ângulo MACD usa diferenças brutas de preço e depende das unidades. Velas padrão são de uma hora; não há stop protetor.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `SmiLength` | `14` |
| `SmiSignalLength` | `3` |
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `SmiAngleThreshold` | `60` |
| `MacdAngleThreshold` | `50` |
| `CandleType` | `01:00:00` |
