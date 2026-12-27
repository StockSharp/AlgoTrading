# Correlação de Volatilidade Crypto com Bitcoin
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia entra em posição comprada quando a volatilidade do Bitcoin sobe junto com o índice BVOL7D e o preço está acima da sua EMA. Sai quando o preço cai abaixo da EMA.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

Observações externas devem ser fornecidas explicitamente. Testes de mecânica com BTC/TON não validam significado econômico ou rentabilidade dessas séries. Dados ausentes ou futuros não são substituídos pelo preço negociado.

```text
VolatilitySecurity must explicitly supply BVOL7D (or the declared external volatility series)
both securities must have finished candles at exactly the same UTC timestamp
VIXFix = 100*(highest(market.Close,VixFixLength)-market.Low)/highest(market.Close,VixFixLength)
E = EMA(market.Close,EmaLength), seeded by SMA
flat and VIXFix > previousVIXFix and external.Close > previousExternalClose and market.Close > E => target +Volume
held long and market.Close < E => target 0
no short entry; no implicit price substitute for the external index
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `VixFixLength` | `22` |
| `EmaLength` | `50` |
| `VolatilitySecurity` | `null` |
