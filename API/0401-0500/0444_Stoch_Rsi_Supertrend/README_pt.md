# Estratégia Stochastic RSI SuperTrend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
rsi = RSI(C, RsiLength); raw = 100 * (rsi - min(rsi, StochLength)) / (max(rsi, StochLength) - min(rsi, StochLength)); flat_range => raw = 50
K = SMA(raw, KLength); D = SMA(K, DLength); ema = EMA(C, EmaLength); ST = SuperTrend(SupertrendLength, SupertrendMultiplier)
L: IsLongEnabled AND C > ema AND ST.up AND K < 20 AND K crosses above D
S: IsShortEnabled AND C < ema AND NOT ST.up AND K > 80 AND K crosses below D
X_L: K > 80 AND K crosses below D; X_S: K < 20 AND K crosses above D; exits take priority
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
| `EmaLength` | `50` |
| `SupertrendLength` | `11` |
| `SupertrendMultiplier` | `2.0` |
| `CooldownBars` | `10` |
| `StochLength` | `14` |
| `KLength` | `3` |
| `DLength` | `3` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |

## Dados e execução

[C#](CS/StochRsiSupertrendStrategy.cs) · [Python](PY/stoch_rsi_supertrend_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
