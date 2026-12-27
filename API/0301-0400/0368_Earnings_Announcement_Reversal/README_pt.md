# Reversão por Anúncio de Resultados

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
R = 100 * (prior_daily_close / prior_daily_close[-LookbackDays] - 1)
date == EventDate: R >= ReversalThreshold => S; R <= -ReversalThreshold => L; R == 0 => no_entry
X_L, X_S: date >= EventDate + HoldingDays
```

EarningsCalendarFile é obrigatório: PublishedAt em UTC .NET O, EventDate em yyyy-MM-dd e BuybackActive 0 ou 1. Usa-se a última atualização publicada até o fechamento real. Prazos contam segunda–sexta. Uma entrada por evento com Volume; a saída programada liquida toda a posição e ordens pendentes evitam duplicatas. Não há ciclos sintéticos nem recompra deduzida do preço.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `LookbackDays` | `5` |
| `HoldingDays` | `3` |
| `ReversalThreshold` | `1.2` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — Caminho obrigatório |

## Dados e execução

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementReversalStrategy.cs) · [Python](PY/earnings_announcement_reversal_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
