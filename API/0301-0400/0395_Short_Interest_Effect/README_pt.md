# Estratégia de Efeito do Interesse a Descoberto

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

Compram-se as K maiores pontuações e vendem-se as K menores, com Capital/(2K) por posição. Os grupos não se sobrepõem; empate total implica alvo zerado. Os alvos são mantidos até a próxima decisão programada, sem stops ou alvos ocultos.

Mensal, na primeira vela concluída sincronizada elegível.

```text
days_to_cover = SharesShort / AverageDailyVolume
score = -days_to_cover; L = top(K, score); S = bottom(K, score)
```

Todos os instrumentos distintos precisam de velas concluídas com a mesma abertura. C_d é o último fechamento de data UTC anterior; o dia atual é excluído das pontuações históricas. Empates usam o ID. Capital é um orçamento bruto fixo na moeda comum; MinTradeUsd exige preços compatíveis com USD. Quantidades são arredondadas ao passo nativo; pequenos ajustes são omitidos, a liquidação total ignora o mínimo e vendas precedem compras. São acompanhadas execuções reais e todas as ordens pendentes.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `CandleType` | `5 min` |
| `Universe` | `[]` |
| `K` | `1` |
| `FactorHistoryFile` | `null` — Caminho obrigatório |
| `MaxAge` | `120 d` |
| `Capital` | `10000` |
| `MinTradeUsd` | `200` |

## Dados e execução

`FactorHistoryFile`

O CSV usa o cabeçalho abaixo, horários UTC .NET O, fatores positivos e pares publicação/instrumento únicos. SharesShort pode ser zero. Lê-se a última publicação até o fechamento sincronizado real, com idade máxima MaxAge. Dados ausentes adiam a nova alocação e zeram alvos antigos no rebalanceamento. O arquivo é validado; fatores não são inferidos de OHLC.

```csv
PublishedAt,SecurityId,SharesShort,AverageDailyVolume
```

[C#](CS/ShortInterestEffectStrategy.cs) · [Python](PY/short_interest_effect_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
