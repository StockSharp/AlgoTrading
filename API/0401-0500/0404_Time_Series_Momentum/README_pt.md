# Estratégia de Momentum de Séries Temporais

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

Mensal, na primeira vela concluída sincronizada elegível.

```text
signal = sign(C_d / C_d[-MomentumPeriod] - 1)
sigma = SD_population(last VolPeriod daily returns) * sqrt(252)
scale = min(MaxLeverage, TargetVolatility / sigma); sigma == 0 => scale = 0
target_i = signal_i * floor((Capital / count(Universe)) * scale_i / current_price_i / VolumeStep_i) * VolumeStep_i
```

Todos os instrumentos distintos precisam de velas concluídas com a mesma abertura. C_d é o último fechamento de data UTC anterior; o dia atual é excluído das pontuações históricas. Empates usam o ID. Capital é um orçamento bruto fixo na moeda comum; MinTradeUsd exige preços compatíveis com USD. Quantidades são arredondadas ao passo nativo; pequenos ajustes são omitidos, a liquidação total ignora o mínimo e vendas precedem compras. São acompanhadas execuções reais e todas as ordens pendentes.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `MomentumPeriod` | `20` |
| `VolPeriod` | `14` |
| `CandleType` | `30 min` |
| `Universe` | `[]` |
| `TargetVolatility` | `0.1` |
| `MaxLeverage` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Dados e execução

[C#](CS/TimeSeriesMomentumStrategy.cs) · [Python](PY/time_series_momentum_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
