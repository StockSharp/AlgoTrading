# Stochastic Implied Volatility Skew

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia compara a diferença entre a volatilidade implícita de puts e calls com sua média. Compra quando a diferença está alta e o K estocástico está baixo, e vende a descoberto na combinação oposta.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
Kraw=100*(C-lowest(L,StochLength))/(highest(H,StochLength)-lowest(L,StochLength))
K=SMA(Kraw,StochK); D=SMA(K,StochD)
skew=published PutIv-published CallIv; mean=SMA(skew,IvPeriod)

L_entry: K < 25 AND skew > mean
S_entry: K > 75 AND skew < mean
X_L: K >= 50
X_S: K <= 50
```

As janelas de suavização K e D devem se formar antes de negociar.

Forneça SignalHistoryFile com o cabeçalho CSV abaixo. PublishedAt usa UTC no formato .NET O, com sete casas fracionárias e Z. Só vale a última publicação não posterior a OpenTime e com idade máxima SignalMaxAge. Sentiment fica em [-1,1], IV é positiva, OI e razões put/call são não negativos. Linhas inválidas ou pares instrumento/publicação duplicados impedem a inicialização. Dados ausentes ou antigos bloqueiam entradas e encerram posições; fatores não são simulados de OHLC.

```csv
PublishedAt,SecurityId,CallIv,PutIv
```

Novas entradas exigem posição zerada. Com posição aberta, a saída tem prioridade. Uma ordem a mercado ajusta a posição executada para +Volume, -Volume ou zero; uma ordem pendente impede outro envio.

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
| `StochLength` | `14` |
| `StochK` | `3` |
| `StochD` | `3` |
| `IvPeriod` | `20` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código-fonte

[C#](CS/StochasticImpliedVolatilitySkewStrategy.cs) | [Python](PY/stochastic_implied_volatility_skew_strategy.py)
