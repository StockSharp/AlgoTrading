# Estratégia de Tendência RSI + EMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
rsi = RSI(C, RsiLength); fast = EMA(C, Ma1Length); slow = EMA(C, Ma2Length)
L: rsi < RsiOversold AND fast > slow; S: rsi > RsiOverbought AND fast > slow
X_L: rsi > RsiOverbought; X_S: rsi < RsiOversold; exits take priority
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
| `RsiLength` | `14` |
| `RsiOverbought` | `70` |
| `RsiOversold` | `30` |
| `Ma1Length` | `20` |
| `Ma2Length` | `50` |
| `CooldownBars` | `10` |

## Dados e execução

[C#](CS/RsiEmaStrategy.cs) · [Python](PY/rsi_ema_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
