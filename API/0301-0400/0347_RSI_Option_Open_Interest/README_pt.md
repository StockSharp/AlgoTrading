# RSI Option Open Interest

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Um novo salto no interesse em aberto das calls junto com a queda do RSI abaixo de 35 abre uma compra. Para a venda, as puts precisam registrar um salto e o RSI deve cruzar 65 para cima.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
r=RSI(RsiPeriod); c,p=published CallOpenInterest,PutOpenInterest
call=c>SMA(c,OiPeriod)+OiDeviationFactor*SD(c,OiPeriod)
put=p>SMA(p,OiPeriod)+OiDeviationFactor*SD(p,OiPeriod)

L_entry: r[t-1] >= 35 AND r < 35 AND call AND NOT call[t-1]
S_entry: r[t-1] <= 65 AND r > 65 AND put AND NOT put[t-1]
X_L: r >= 52
X_S: r <= 48
```

Forneça SignalHistoryFile com o cabeçalho CSV abaixo. PublishedAt usa UTC no formato .NET O, com sete casas fracionárias e Z. Só vale a última publicação não posterior a OpenTime e com idade máxima SignalMaxAge. Sentiment fica em [-1,1], IV é positiva, OI e razões put/call são não negativos. Linhas inválidas ou pares instrumento/publicação duplicados impedem a inicialização. Dados ausentes ou antigos bloqueiam entradas e encerram posições; fatores não são simulados de OHLC.

```csv
PublishedAt,SecurityId,CallOpenInterest,PutOpenInterest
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
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `OiPeriod` | `20` |
| `OiDeviationFactor` | `2m` |
| `StopLoss` | `2m` |
| `CooldownBars` | `18` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código-fonte

[C#](CS/RsiWithOptionOpenInterestStrategy.cs) | [Python](PY/rsi_with_option_open_interest_strategy.py)
