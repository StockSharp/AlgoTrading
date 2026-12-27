# Estratégia Bollinger Winner Lite

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
middle = SMA(C, BBLength); lower/upper = middle +/- BBMultiplier * SD_population(C, BBLength)
body_percent = 100 * abs(C - O) / (H - L); H == L => body_percent = 0
L: C < lower AND body_percent > CandlePercent; S: ShowShort AND C > upper AND body_percent > CandlePercent
X_L: C >= middle; X_S: C <= middle
```

São avaliadas novas velas concluídas após formação completa. SMA e desvio populacional incluem o fechamento atual; EMA inicia com SMA e ATR/RSI usam Wilder. As ordens ajustam a posição real para +Volume, -Volume ou zero. Horários duplicados e ordens pendentes impedem envios duplicados.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `CandleType` | `5 min` |
| `BBLength` | `20` |
| `BBMultiplier` | `2` |
| `CandlePercent` | `30` |
| `ShowShort` | `false` |
| `CooldownBars` | `10` |

## Dados e execução

[C#](CS/BollingerWinnerLiteStrategy.cs) · [Python](PY/bollinger_winner_lite_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
