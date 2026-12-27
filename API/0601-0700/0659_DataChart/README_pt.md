# Estratégia de Gráfico de Dados
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Coleta amostras de deslocamento de preço durante um período configurável e as normaliza por ATR ou percentual para análise de dispersão.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Só velas novas concluídas atualizam resultados. Entradas incompletas, repetidas ou anteriores mantêm o estado. C# e Python calculam igualmente; o módulo não registra ordens de negociação.

```text
displacement = Close[i] - Close[i-DisplacementPeriod]
Normalization=Percent: sample = 100*(Close[i]/Close[i-DisplacementPeriod]-1)
Normalization=Absolute: sample = displacement/WilderATR(AtrLength)[i]
Absolute denotes ATR multiples, not a raw quote-currency displacement
skip unformed windows, zero price denominators and zero ATR
retain only MaxSamples latest normalized samples in chronological order
SampleCount/GetSample expose scatter-analysis inputs; no orders
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Minutes` |
| `DisplacementPeriod` | `20` |
| `AtrLength` | `14` |
| `MaxSamples` | `500` |
| `Normalization` | `UnitTypes.Percent` |
