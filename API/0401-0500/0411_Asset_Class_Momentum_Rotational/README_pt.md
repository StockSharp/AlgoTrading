# Estratégia Rotacional de Momentum por Classe de Ativo

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

Capital é dividido igualmente entre os líderes selecionados, e as outras posições ficam zeradas. Apenas compras; a classificação programada substitui a carteira anterior, sem stop ou alvo separado.

Mensal, na primeira vela concluída sincronizada elegível.

```text
score = C_d / C_d[-RocLength] - 1; eligible: score > 0 AND C_d > SMA(C_d, SmaPeriod)
selected = top(TopN, eligible); empty_selection => cash
```

Todos os instrumentos distintos precisam de velas concluídas com a mesma abertura. C_d é o último fechamento de data UTC anterior; o dia atual é excluído das pontuações históricas. Empates usam o ID. Capital é um orçamento bruto fixo na moeda comum; MinTradeUsd exige preços compatíveis com USD. Quantidades são arredondadas ao passo nativo; pequenos ajustes são omitidos, a liquidação total ignora o mínimo e vendas precedem compras. São acompanhadas execuções reais e todas as ordens pendentes.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `RocLength` | `14` |
| `SmaPeriod` | `30` |
| `CandleType` | `15 min` |
| `Universe` | `[]` |
| `TopN` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Dados e execução

[C#](CS/AssetClassMomentumRotationalStrategy.cs) · [Python](PY/asset_class_momentum_rotational_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
