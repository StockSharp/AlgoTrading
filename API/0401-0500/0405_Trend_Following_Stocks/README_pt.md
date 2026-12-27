# Estratégia de Seguidor de Tendência em Ações

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
MA = SMA(C, MaLength); first_formed_candle_of_UTC_week => C > MA: L; C < MA: S
best = highest_close_since_entry_signal (L), lowest_close_since_entry_signal (S)
X_L: C < MA OR C <= best - ATR(AtrLen) * AtrMultiplier
X_S: C > MA OR C >= best + ATR(AtrLen) * AtrMultiplier
```

São avaliadas novas velas concluídas após formação completa. SMA e desvio populacional incluem o fechamento atual; EMA inicia com SMA e ATR/RSI usam Wilder. As ordens ajustam a posição real para +Volume, -Volume ou zero. Horários duplicados e ordens pendentes impedem envios duplicados.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `AtrLen` | `14` |
| `AtrMultiplier` | `2.5` |
| `CooldownBars` | `10` |
| `CandleType` | `15 min` |
| `MaLength` | `40` |

## Dados e execução

[C#](CS/TrendFollowingStocksStrategy.cs) · [Python](PY/trend_following_stocks_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
