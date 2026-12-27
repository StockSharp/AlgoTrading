# Estratégia de cruzamento EMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
ema = EMA(C, EmaLength); L: IsLongEnabled AND C crosses above ema; S: IsShortEnabled AND C crosses below ema
X_L: C crosses below ema; X_S: C crosses above ema; enabled opposite entries reach the full opposite target
native take profit = TakeProfitPercent%; native stop loss = StopLossPercent%; zero disables each component
```

São avaliadas novas velas concluídas após formação completa. SMA e desvio populacional incluem o fechamento atual; EMA inicia com SMA e ATR/RSI usam Wilder. As ordens ajustam a posição real para +Volume, -Volume ou zero. Horários duplicados e ordens pendentes impedem envios duplicados.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

A proteção percentual nativa usa o preço médio real, monitora bid/ask e liquida toda a posição executada a mercado. O preço executado pode diferir do gatilho.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `CandleType` | `30 min` |
| `EmaLength` | `20` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |

## Dados e execução

[C#](CS/StratBaseStrategy.cs) · [Python](PY/strat_base_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
