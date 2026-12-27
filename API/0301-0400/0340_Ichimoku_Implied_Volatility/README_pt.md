# Ichimoku Implied Volatility

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
T,K,A,B=Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
v=published ImpliedVolatility; active=v > SMA(v,IVPeriod)
bull=C>max(A,B) AND T>K AND active; bear=C<min(A,B) AND T<K AND active

L_entry: bull AND NOT bull[t-1]
S_entry: bear AND NOT bear[t-1]
X_L: C <= max(A,B) OR C < K
X_S: C >= min(A,B) OR C > K
```

A e B são os valores Senkou deslocados do indicador Ichimoku do StockSharp. Não há entrada com o preço dentro da nuvem.

Forneça SignalHistoryFile com o cabeçalho CSV abaixo. PublishedAt usa UTC no formato .NET O, com sete casas fracionárias e Z. Só vale a última publicação não posterior a OpenTime e com idade máxima SignalMaxAge. Sentiment fica em [-1,1], IV é positiva, OI e razões put/call são não negativos. Linhas inválidas ou pares instrumento/publicação duplicados impedem a inicialização. Dados ausentes ou antigos bloqueiam entradas e encerram posições; fatores não são simulados de OHLC.

```csv
PublishedAt,SecurityId,ImpliedVolatility
```

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`CooldownBars`

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `IVPeriod` | `20` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |
| `SignalHistoryFile` | `(string)null` |
| `SignalMaxAge` | `TimeSpan.FromDays(1)` |

## Código-fonte

[C#](CS/IchimokuWithImpliedVolatilityStrategy.cs) | [Python](PY/ichimoku_implied_volatility_strategy.py)
