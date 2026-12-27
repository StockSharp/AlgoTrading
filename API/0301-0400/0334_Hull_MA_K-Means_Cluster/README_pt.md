# Hull MA K-Means Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
h=Hull(C,HullPeriod); f=[(C/C[t-1]-1), RSI(RsiPeriod)/100,V]
z=Lloyd3(f,ClusterDataLength); distance=AtrMultiplier*ATR(AtrPeriod)[entry]

L_entry: h > h[t-1] AND z = +1
S_entry: h < h[t-1] AND z = -1
X_L: h < h[t-1] OR C <= E-distance
X_S: h > h[t-1] OR C >= E+distance
```

Lloyd3 executa K-means real com três grupos sobre toda a janela móvel. Cada atributo é normalizado min-max; atributos constantes recebem 0.5. Os centros iniciais são a primeira, mediana e última linha ordenadas por feature0+feature1 e depois feature2. Atribui pela distância euclidiana ao quadrado e recalcula médias até estabilizar ou completar 32 iterações; grupos vazios mantêm o centro. O grupo da última linha é classificado pela mesma ordem dos centros: baixo=-1, médio=0, alto=+1.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

A distância ATR fica fixa no sinal de entrada. O stop é calculado a partir do preço médio real executado, verificado no fechamento das velas e executado a mercado; não é móvel. Não há alvo de lucro.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `HullPeriod` | `9` |
| `ClusterDataLength` | `50` |
| `RsiPeriod` | `14` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |

## Código-fonte

[C#](CS/HullKMeansClusterStrategy.cs) | [Python](PY/hull_kmeans_cluster_strategy.py)
