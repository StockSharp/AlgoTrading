# Estratégia de Momentum de Fundos Mútuos

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

Capital é dividido igualmente entre os líderes selecionados, e as outras posições ficam zeradas. Apenas compras; a classificação programada substitui a carteira anterior, sem stop ou alvo separado.

Trimestral: primeira decisão válida em janeiro–março, abril–junho, julho–setembro ou outubro–dezembro.

```text
score = C_d / C_d[-MomentumPeriod] - 1; selected = top(1, score)
```

Todos os instrumentos distintos precisam de velas concluídas com a mesma abertura. C_d é o último fechamento de data UTC anterior; o dia atual é excluído das pontuações históricas. Empates usam o ID. Capital é um orçamento bruto fixo na moeda comum; MinTradeUsd exige preços compatíveis com USD. Quantidades são arredondadas ao passo nativo; pequenos ajustes são omitidos, a liquidação total ignora o mínimo e vendas precedem compras. São acompanhadas execuções reais e todas as ordens pendentes.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `MomentumPeriod` | `32` |
| `CandleType` | `4 h` |
| `Universe` | `[]` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Dados e execução

[C#](CS/MutualFundMomentumStrategy.cs) · [Python](PY/mutual_fund_momentum_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
