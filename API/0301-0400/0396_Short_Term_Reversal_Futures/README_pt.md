# Estratégia de Reversão de Curto Prazo em Futuros

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

Compram-se as K maiores pontuações e vendem-se as K menores, com Capital/(2K) por posição. Os grupos não se sobrepõem; empate total implica alvo zerado.

Por padrão as posições permanecem até o próximo rebalanceamento. Um `StopMultiplier` positivo ativa um stop por posição. A distância é o multiplicador vezes a média das variações absolutas dos fechamentos diários nos últimos `LookbackPeriod` intervalos completos. Se a vela fechar contra a posição a essa distância ou mais do preço médio de execução, apenas essa posição será encerrada a mercado até a próxima classificação. O stop fica desativado se o multiplicador ou a distância for zero.

Diária; os sinais usam apenas fechamentos de datas anteriores.

```text
score = -(C_d / C_d[-LookbackPeriod] - 1); L = top(K, score); S = bottom(K, score)
```

Todos os instrumentos distintos precisam de velas concluídas com a mesma abertura. C_d é o último fechamento de data UTC anterior; o dia atual é excluído das pontuações históricas. Empates usam o ID. Capital é um orçamento bruto fixo na moeda comum; MinTradeUsd exige preços compatíveis com USD. Quantidades são arredondadas ao passo nativo; pequenos ajustes são omitidos, a liquidação total ignora o mínimo e vendas precedem compras. São acompanhadas execuções reais e todas as ordens pendentes.

`C_d[-n]` é o fechamento de n sessões antes de `C_d`. O valor de um contrato futuro linear é o preço atual vezes `Security.Multiplier` (1 se ausente). Divide-se o orçamento de cada posição por esse valor e arredonda-se para baixo conforme o passo de volume. O mesmo multiplicador se aplica a `MinTradeUsd`.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `LookbackPeriod` | `5` |
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |
| `StopMultiplier` | `0` |

## Dados e execução

[C#](CS/ShortTermReversalFuturesStrategy.cs) · [Python](PY/short_term_reversal_futures_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
