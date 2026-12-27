# Estratégia ADX e momento de regressão

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
m = linear_regression_slope(C, MomentumLength); a = ADX(AdxLength)
m_peak: m[t-1] > m[t-2] AND m[t-1] > m; a_peak: a[t-1] > a[t-2] AND a[t-1] > a
L: a > AdxKeyLevel AND ((m_peak AND a < a[t-1]) OR (a_peak AND m[t-1] < 0 AND m > m[t-1]))
X_L: a < AdxKeyLevel OR (IsMomentumExitEnabled AND m_peak); exits take priority; S = disabled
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
| `AdxLength` | `14` |
| `AdxKeyLevel` | `20` |
| `CooldownBars` | `10` |
| `MomentumLength` | `20` |
| `IsMomentumExitEnabled` | `true` |

## Dados e execução

[C#](CS/AdxTesterStrategy.cs) · [Python](PY/adx_tester_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
