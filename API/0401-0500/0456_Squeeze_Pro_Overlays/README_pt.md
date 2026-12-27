# Estratégia de Squeeze Pro Overlays

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
BB = SMA(C, SqueezeLength) +/- BbMultiplier * SD_population(C, SqueezeLength)
KC(width) = EMA(C, SqueezeLength) +/- width * ATR(SqueezeLength)
widths = KeltnerNarrow < KeltnerMedium < KeltnerWide; LastSqueezeLevel = Narrow / Medium / Wide / None
release: previous_level != None AND current_level == None
L: release AND linear_regression_slope(C, SqueezeLength) > 0; S: release AND slope < 0
opposite_release => reverse_or_flat_during_entry_cooldown
```

São avaliadas novas velas concluídas após formação completa. SMA e desvio populacional incluem o fechamento atual; EMA inicia com SMA e ATR/RSI usam Wilder. As ordens ajustam a posição real para +Volume, -Volume ou zero. Horários duplicados e ordens pendentes impedem envios duplicados.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `CandleType` | `30 min` |
| `SqueezeLength` | `20` |
| `CooldownBars` | `10` |
| `BbMultiplier` | `2` |
| `KeltnerNarrow` | `1` |
| `KeltnerMedium` | `1.5` |
| `KeltnerWide` | `2` |

## Dados e execução

[C#](CS/SqueezeProOverlaysStrategy.cs) · [Python](PY/squeeze_pro_overlays_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
