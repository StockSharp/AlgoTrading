# Estratégia de Rastreamento de Estatísticas Covid
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia que opera com base na taxa de crescimento de casos confirmados de COVID-19.
A estratégia vende quando o crescimento de casos acelera e compra quando o crescimento desacelera.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

Observações externas devem ser fornecidas explicitamente. Testes de mecânica com BTC/TON não validam significado econômico ou rentabilidade dessas séries. Dados ausentes ou futuros não são substituídos pelo preço negociado.

```text
PublishCases(region, publishedUtc, cumulativeCases) supplies external observations
publications for each region must increase in time, with nondecreasing nonnegative cases
only Region observations with publishedUtc <= candle.OpenTime are visible
L = Lookback; require 2*L+1 visible observations
growth = (cases[-1]-cases[-1-L]) / (cases[-1-L]-cases[-1-2*L])
zero denominator or insufficient publications => no signal
growth < 1 => target +Volume; growth > 1 => target -Volume; growth == 1 => hold
market OHLC is execution data only; no automatic COVID download or price proxy
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 Minutes` |
| `Region` | `"US"` |
| `Lookback` | `2` |
