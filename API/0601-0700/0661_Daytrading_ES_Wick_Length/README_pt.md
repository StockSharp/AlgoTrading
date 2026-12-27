# Estratégia de Daytrading ES por Comprimento de Pavio
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia entra em uma posição comprada quando o comprimento total do pavio de um candle supera sua média móvel mais um deslocamento, e sai após manter a posição por um número fixo de barras.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

```text
W = max(0,High-max(Open,Close)) + max(0,min(Open,Close)-Low)
window = PREVIOUS MaLength finished candles, excluding the signal candle
MaType=VolumeWeighted: average = sum(W*Volume)/sum(Volume)
MaType=Simple or all volumes zero: average = arithmetic mean(W)
flat and W > average + MaOffset*Security.PriceStep => buy Volume
close the actual remaining long after exactly HoldPeriods subsequent finished candles
no short or independent price stop
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `MaType` | `"VolumeWeighted"` |
| `MaOffset` | `10` |
| `HoldPeriods` | `18` |
