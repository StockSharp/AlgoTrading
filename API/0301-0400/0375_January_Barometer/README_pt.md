# Estratégia do Barômetro de Janeiro

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
JanuaryReturn = last_January_close / first_January_open - 1
February: JanuaryReturn > 0 => Security; otherwise => CashSecurityId
January AND last_weekday_of_December => CashSecurityId; CashSecurityId == null => cash
target = existing_selected_quantity OR floor(Capital / price / VolumeStep) * VolumeStep
```

Todos os instrumentos distintos precisam de velas concluídas com a mesma abertura. C_d é o último fechamento de data UTC anterior; o dia atual é excluído das pontuações históricas. Empates usam o ID. Capital é um orçamento bruto fixo na moeda comum; MinTradeUsd exige preços compatíveis com USD. Quantidades são arredondadas ao passo nativo; pequenos ajustes são omitidos, a liquidação total ignora o mínimo e vendas precedem compras. São acompanhadas execuções reais e todas as ordens pendentes.

As datas UTC seguem segunda–sexta sem fonte de feriados da bolsa. A execução ocorre na primeira vela concluída disponível do intervalo; a vela diária não permite operar retroativamente na abertura. Mantém-se a quantidade inicial e liquida-se toda a posição fora da janela. O tamanho usa Capital e lotes nativos, sem stop ou alvo separado.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `CandleType` | `5 min` |
| `CashSecurityId` | `null` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Dados e execução

[C#](CS/JanuaryBarometerStrategy.cs) · [Python](PY/january_barometer_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
