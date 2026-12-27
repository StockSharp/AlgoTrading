# RSI Dynamic Overbought Oversold

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
r = RSI(RsiPeriod); p = SMA(C, MovingAvgPeriod)
mu = SMA(r, MovingAvgPeriod); sigma = SD(r, MovingAvgPeriod)
low = max(mu - StdDevMultiplier*sigma, 15); high = min(mu + StdDevMultiplier*sigma, 85)

L_entry: r <= low AND C >= 0.995*p
S_entry: r >= high AND C <= 1.005*p
X_L: r >= mu OR C < 0.995*p
X_S: r <= mu OR C > 1.005*p
```

Novas entradas exigem posição zerada. Com posição aberta, a saída tem prioridade. Uma ordem a mercado ajusta a posição executada para +Volume, -Volume ou zero; uma ordem pendente impede outro envio.

Após uma ordem de sinal, a pausa bloqueia entradas e saídas por sinal pelo número configurado de amostras formadas seguintes. A proteção nativa permanece ativa.

`CooldownBars`

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = StopLossPercent %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `RsiPeriod` | `14` |
| `MovingAvgPeriod` | `50` |
| `StdDevMultiplier` | `2m` |
| `StopLossPercent` | `2m` |
| `CooldownBars` | `48` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Código-fonte

[C#](CS/RsiDynamicOverboughtOversoldStrategy.cs) | [Python](PY/rsi_dynamic_overbought_oversold_strategy.py)
