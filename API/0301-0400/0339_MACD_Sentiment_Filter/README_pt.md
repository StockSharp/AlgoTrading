# MACD Sentiment Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O cruzamento de zero do histograma MACD só abre posição se o sentimento publicado superar o limite na mesma direção.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
h=MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
s=published Sentiment

L_entry: h[t-1] <= 0 AND h > 0 AND s > Threshold
S_entry: h[t-1] >= 0 AND h < 0 AND s < -Threshold
X_L: h <= 0 OR s < 0
X_S: h >= 0 OR s > 0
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
| `MacdFast` | `12` |
| `MacdSlow` | `26` |
| `MacdSignal` | `9` |
| `Threshold` | `0.5m` |
| `CooldownBars` | `24` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código-fonte

[C#](CS/MacdWithSentimentFilterStrategy.cs) | [Python](PY/macd_with_sentiment_filter_strategy.py)
