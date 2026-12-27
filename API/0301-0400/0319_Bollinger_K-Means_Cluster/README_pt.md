# Bollinger K-Means Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
B = Bollinger(C,BollingerLength,BollingerDeviation)
f = [C, RSI(14)/100, V]; z = Lloyd3(f,KMeansHistoryLength)
buffer = max(0.1*ATR(14),PriceStep)

L_entry: C < B.lower-buffer AND z = -1
S_entry: C > B.upper+buffer AND z = +1
X_L: C > B.middle
X_S: C < B.middle
```

Lloyd3 executa K-means real com três grupos sobre toda a janela móvel. Cada atributo é normalizado min-max; atributos constantes recebem 0.5. Os centros iniciais são a primeira, mediana e última linha ordenadas por feature0+feature1 e depois feature2. Atribui pela distância euclidiana ao quadrado e recalcula médias até estabilizar ou completar 32 iterações; grupos vazios mantêm o centro. O grupo da última linha é classificado pela mesma ordem dos centros: baixo=-1, médio=0, alto=+1.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = 2 %
TP = 2 %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `BollingerLength` | `20` |
| `BollingerDeviation` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `KMeansHistoryLength` | `50` |

## Código-fonte

[C#](CS/BollingerKMeansStrategy.cs) | [Python](PY/bollinger_kmeans_strategy.py)
