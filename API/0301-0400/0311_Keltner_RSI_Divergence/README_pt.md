# Keltner RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
p = EMA(C,EmaPeriod); a = ATR(AtrPeriod); r = RSI(RsiPeriod)
div = divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C <= p-AtrMultiplier*a+0.1*a
S_entry: div < 0 AND C >= p+AtrMultiplier*a-0.1*a
X_L: C >= p OR r >= 50
X_S: C <= p OR r <= 50
```

A divergência compara duas janelas anteriores disjuntas de DivergenceLookback velas, sem a vela atual. Uma mínima menor com oscilador maior nessa mínima é altista; uma máxima maior com oscilador menor é baixista. Empates usam o extremo anterior; a divergência altista tem prioridade.

Novas entradas exigem posição zerada. Com posição aberta, a saída tem prioridade. Uma ordem a mercado ajusta a posição executada para +Volume, -Volume ou zero; uma ordem pendente impede outro envio.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`CooldownBars`

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = StopLossPercent %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2m` |
| `RsiPeriod` | `14` |
| `CooldownBars` | `72` |
| `StopLossPercent` | `2m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Código-fonte

[C#](CS/KeltnerWithRsiDivergenceStrategy.cs) | [Python](PY/keltner_rsi_divergence_strategy.py)
