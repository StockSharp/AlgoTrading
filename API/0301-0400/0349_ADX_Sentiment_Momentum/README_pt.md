# ADX Sentiment Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O ADX filtra tendências fracas. A direção do cruzamento de +DI e −DI deve acompanhar a mudança do sentimento publicado durante SentimentPeriod.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
a,+DI,-DI=ADX(AdxPeriod); s=published Sentiment
m=s[t]-s[t-SentimentPeriod]

L_entry: a >= AdxThreshold AND +DI[t-1] <= -DI[t-1] AND +DI > -DI AND m > 0
S_entry: a >= AdxThreshold AND +DI[t-1] >= -DI[t-1] AND +DI < -DI AND m < 0
X_L: a < 20 OR m < 0
X_S: a < 20 OR m > 0
```

Forneça SignalHistoryFile com o cabeçalho CSV abaixo. PublishedAt usa UTC no formato .NET O, com sete casas fracionárias e Z. Só vale a última publicação não posterior a OpenTime e com idade máxima SignalMaxAge. Sentiment fica em [-1,1], IV é positiva, OI e razões put/call são não negativos. Linhas inválidas ou pares instrumento/publicação duplicados impedem a inicialização. Dados ausentes ou antigos bloqueiam entradas e encerram posições; fatores não são simulados de OHLC.

```csv
PublishedAt,SecurityId,Sentiment
```

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`CooldownBars`

A proteção local usa o preço real de entrada, monitora as ofertas de compra e venda e encerra toda a posição a mercado. O preço de execução pode diferir do gatilho.

```text
SL = StopLoss %
TP = 2%
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `AdxPeriod` | `14` |
| `AdxThreshold` | `25m` |
| `SentimentPeriod` | `5` |
| `StopLoss` | `2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código-fonte

[C#](CS/AdxSentimentMomentumStrategy.cs) | [Python](PY/adx_sentiment_momentum_strategy.py)
