# Estratégia de Anomalia de Sentimento Noturno

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

## Regras de negociação

```text
L: SessionClose <= close_time < SessionClose + CandleType AND published_sentiment > EntryThreshold
X_L: next_session_date AND close_time >= SessionOpen; target = Volume
PublishedAt <= actual_candle_close; actual_candle_close - PublishedAt <= MaxAge; Sentiment in [-1, 1]
```

`C_d[-n]` é o fechamento n sessões diárias observadas antes de C_d. A classificação usa apenas datas anteriores. `crosses above/below` compara valores formados atuais e anteriores; igualdade isolada não é cruzamento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| `EntryThreshold` | `0.4` |
| `CandleType` | `4 h` |
| `SignalHistoryFile` | `null` — Caminho obrigatório |
| `MaxAge` | `1 d` |
| `SessionOpen` | `9 h` |
| `SessionClose` | `16 h` |

## Dados e execução

```csv
PublishedAt,SecurityId,Sentiment
```

SignalHistoryFile é obrigatório com o cabeçalho abaixo. Sentiment fica em [-1,1], PublishedAt usa UTC .NET O e publicações duplicadas são rejeitadas. No fechamento usa-se o último valor já publicado até o fechamento real e com idade máxima MaxAge. Acima de EntryThreshold compra-se uma vez por data, liquidando toda a posição na primeira vela concluída após SessionOpen de um dia útil posterior. A posição de sexta pode atravessar o fim de semana. Não há stop ou alvo separado.

[C#](CS/OvernightSentimentAnomalyStrategy.cs) · [Python](PY/overnight_sentiment_anomaly_strategy.py)

São regras executáveis, não promessa de rentabilidade. Os testes de calendário atribuem datas explícitas a velas completas do arquivo BTC/TON para validar a mecânica; não representam retornos históricos de ações, fundos, moedas, commodities ou resultados.
