# Estratégia de Máxima de 52 Semanas

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
prior_high = max(H[t-HighPeriod .. t-1]); prior_low = min(L[t-HighPeriod .. t-1])
L: C > prior_high; X_L: C < prior_low OR C <= highest_close_since_entry_signal * ExitRatio
HighPeriod counts candles; 252 daily candles select a trading-year window; default window = 50 candles
```

São avaliadas novas velas concluídas após formação completa. SMA e desvio populacional incluem o fechamento atual; EMA inicia com SMA e ATR/RSI usam Wilder. As ordens ajustam a posição real para +Volume, -Volume ou zero. Horários duplicados e ordens pendentes impedem envios duplicados.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `HighPeriod` | `50` |
| `ExitRatio` | `0.92` |
| `CooldownBars` | `15` |
| `CandleType` | `15 min` |

## Dados e execução

[C#](CS/Weeks52HighStrategy.cs) · [Python](PY/weeks52_high_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
