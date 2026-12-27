# Ichimoku Volume Cluster

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
T,K,A,B = Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
spike = V > SMA(V,VolumeAvgPeriod) + VolumeStdDevMultiplier*SD(V,VolumeAvgPeriod)

L_entry: spike AND C > max(A,B) AND T > K
S_entry: spike AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A e B são os valores Senkou deslocados do indicador Ichimoku do StockSharp. Não há entrada com o preço dentro da nuvem.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `VolumeAvgPeriod` | `20` |
| `VolumeStdDevMultiplier` | `2.0m` |
| `CandleType` | `TimeSpan.FromHours(1).TimeFrame()` |

## Código-fonte

[C#](CS/IchimokuVolumeClusterStrategy.cs) | [Python](PY/ichimoku_volume_cluster_strategy.py)
