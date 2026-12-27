# VWAP Behavioral Bias Filter

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
p=cumulative VWAP((H+L+C)/3,V); r=100*(C/O-1) over BiasWindowSize
m=sum(last 5 r); v=SD(r); n=max same-sign run length minus 1
b=abs(C-O)/(H-L), or 0 if H=L
score=clamp(clamp(m/2,-.5,.5)+sign(m)*min(.3,v/10)
 +sign(m)*min(.2,n/10)+(1 if C>O else -1)*b*.2,-1,1)

L_entry: C < p AND score < -BiasThreshold
S_entry: C > p AND score > BiasThreshold
X_L: C > p
X_S: C < p
```

A pontuação bias é uma heurística explícita de preço e velas, não sentimento observado de investidores, notícias ou medida psicológica.

VWAP acumula preço típico × volume desde a inicialização, sem reinício diário. Com volume acumulado zero, o valor não está formado.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = StopLoss %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `BiasThreshold` | `0.5m` |
| `BiasWindowSize` | `20` |
| `StopLoss` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/VwapWithBehavioralBiasFilterStrategy.cs) | [Python](PY/vwap_with_behavioral_bias_filter_strategy.py)
