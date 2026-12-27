# Ichimoku Volatility Contraction

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Durante uma contração do ATR, o fechamento deve ficar fora da nuvem de Ichimoku. A posição relativa de Tenkan e Kijun deve confirmar a direção.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
T,K,A,B=Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
a=ATR(AtrPeriod); squeeze=a <= SMA(a,AtrPeriod)-DeviationFactor*SD(a,AtrPeriod)

L_entry: squeeze AND C > max(A,B) AND T > K
S_entry: squeeze AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A e B são os valores Senkou deslocados do indicador Ichimoku do StockSharp. Não há entrada com o preço dentro da nuvem.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

O stop é de 1% e o alvo de lucro de 2%. A proteção local usa o preço real de entrada, monitora as ofertas de compra e venda e encerra toda a posição a mercado. O preço de execução pode diferir do gatilho.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `AtrPeriod` | `14` |
| `DeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/IchimokuVolatilityContractionStrategy.cs) | [Python](PY/ichimoku_volatility_contraction_strategy.py)
