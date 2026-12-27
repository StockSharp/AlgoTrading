# CCI Put Call Ratio Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
c=CCI(CciPeriod); p=published PutCallRatio
distance=AtrMultiplier*ATR(14)[entry]

L_entry: C < C[t-1] AND p > p[t-1] AND c[t-1] >= -100 AND c < -100
S_entry: C > C[t-1] AND p < p[t-1] AND c[t-1] <= 100 AND c > 100
X_L: c >= 20 OR C <= E-distance
X_S: c <= -20 OR C >= E+distance
```

Forneça SignalHistoryFile com o cabeçalho CSV abaixo. PublishedAt usa UTC no formato .NET O, com sete casas fracionárias e Z. Só vale a última publicação não posterior a OpenTime e com idade máxima SignalMaxAge. Sentiment fica em [-1,1], IV é positiva, OI e razões put/call são não negativos. Linhas inválidas ou pares instrumento/publicação duplicados impedem a inicialização. Dados ausentes ou antigos bloqueiam entradas e encerram posições; fatores não são simulados de OHLC.

```csv
PublishedAt,SecurityId,PutCallRatio
```

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`CooldownBars`

A distância ATR fica fixa no sinal de entrada. O stop é calculado a partir do preço médio real executado, verificado no fechamento das velas e executado a mercado; não é móvel. Não há alvo de lucro.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `CciPeriod` | `20` |
| `AtrMultiplier` | `2m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código-fonte

[C#](CS/CciPutCallRatioDivergenceStrategy.cs) | [Python](PY/cci_put_call_ratio_divergence_strategy.py)
