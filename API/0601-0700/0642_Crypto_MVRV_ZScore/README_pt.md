# Estratégia Crypto MVRV ZScore
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica o conceito MVRV Z-Score para detectar extremos entre o valor de mercado e o valor realizado.
As posições são abertas quando o z-score do spread cruza limiares predefinidos e fechadas em cruzamentos opostos.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

Observações externas devem ser fornecidas explicitamente. Testes de mecânica com BTC/TON não validam significado econômico ou rentabilidade dessas séries. Dados ausentes ou futuros não são substituídos pelo preço negociado.

```text
RealizedValueSecurity must explicitly identify a distinct external realized-value series
both input closes must share the same finished UTC candle timestamp; missing pairs are discarded
spread = market.Close - realizedValue.Close
window = last ZScoreCalculationPeriod synchronized spreads
z = (spread - mean(window)) / populationStandardDeviation(window)
zero deviation clears previous z and produces no signal
previousZ <= LongEntryThreshold and z > LongEntryThreshold => long signal
previousZ >= ShortEntryThreshold and z < ShortEntryThreshold => short signal
TradeDirection=null: target +Volume/-Volume; Buy/Sell permits that entry direction
an opposite forbidden-entry signal still closes an existing position
default 252 daily pairs require an external dataset with sufficient history
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Days` |
| `ZScoreCalculationPeriod` | `252` |
| `LongEntryThreshold` | `0.382` |
| `ShortEntryThreshold` | `-0.382` |
| `TradeDirection` | `null` |
| `RealizedValueSecurity` | `null` |
