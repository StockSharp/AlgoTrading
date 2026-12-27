# Estratégia de Limites de Preço de Futuros de Ações CME

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia calcula os níveis de limite de preço diários para futuros de ações CME. Captura um preço de referência em uma hora especificada e calcula os limites de alta/baixa (+/-5%), bem como os níveis de limite de baixa de -7%, -13% e -20%. Os resultados são gravados no log para monitoramento.

## Regras de cálculo e execução

```text
new_UTC_date -> clear_reference
ManualReference > 0 -> reference = ManualReference
otherwise first_finished_candle_at_or_after_OffsetHour_UTC -> reference = close
freeze_reference_for_the_UTC_day
LimitUp5 = reference * 1.05; LimitDown5 = reference * 0.95
if ShowLimitDownLevels:
    LimitDown7 = reference * 0.93
    LimitDown13 = reference * 0.87
    LimitDown20 = reference * 0.80
orders = none
```

Só velas novas concluídas atualizam resultados. Entradas incompletas, repetidas ou anteriores mantêm o estado. C# e Python calculam igualmente; o módulo não registra ordens de negociação.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `ManualReference` | `0` |
| `ShowLimitDownLevels` | `true` |
| `OffsetHour` | `0` |
| `CandleType` | `00:01:00` |
