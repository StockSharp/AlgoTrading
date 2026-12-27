# Estratégia de Estrutura a Termo em Commodities

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

O rebalanceamento é mensal com velas concluídas sincronizadas. As curvas elegíveis são reavaliadas imediatamente se o carry de uma posição muda de sinal ou entra na janela RollDays; uma curva substituta válida pode receber a alocação liberada.

```text
Curves = ["frontId|deferredId", ...]; expiry_deferred > expiry_front
carry = log(price_front / price_deferred) * 365 / (expiry_deferred - expiry_front).TotalDays
L: K highest positive carry; S: K lowest negative carry; traded instruments = front contracts
budget_per_leg = Capital / (2 * K)
X: candle_date >= expiry_front.Date - RollDays; rollover requires another configured eligible curve
```

Todos os instrumentos distintos precisam de velas concluídas com a mesma abertura. C_d é o último fechamento de data UTC anterior; o dia atual é excluído das pontuações históricas. Empates usam o ID. Capital é um orçamento bruto fixo na moeda comum; MinTradeUsd exige preços compatíveis com USD. Quantidades são arredondadas ao passo nativo; pequenos ajustes são omitidos, a liquidação total ignora o mínimo e vendas precedem compras. São acompanhadas execuções reais e todas as ordens pendentes.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `CandleType` | `30 min` |
| `Curves` | `[]` |
| `K` | `1` |
| `RollDays` | `5` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Dados e execução

[C#](CS/TermStructureCommoditiesStrategy.cs) · [Python](PY/term_structure_commodities_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
