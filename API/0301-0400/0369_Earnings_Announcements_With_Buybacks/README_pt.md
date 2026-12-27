# Anúncios de Resultados com Recompras de Ações

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
L: EventDate - DaysBefore <= date <= EventDate AND BuybackActive == 1
X_L: date >= EventDate + DaysAfter
```

EarningsCalendarFile é obrigatório: PublishedAt em UTC .NET O, EventDate em yyyy-MM-dd e BuybackActive 0 ou 1. Usa-se a última atualização publicada até o fechamento real. Prazos contam segunda–sexta. Uma entrada por evento com Volume; a saída programada liquida toda a posição e ordens pendentes evitam duplicatas. Não há ciclos sintéticos nem recompra deduzida do preço.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `DaysBefore` | `5` |
| `DaysAfter` | `1` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — Caminho obrigatório |

## Dados e execução

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementsWithBuybacksStrategy.cs) · [Python](PY/earnings_announcements_with_buybacks_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
