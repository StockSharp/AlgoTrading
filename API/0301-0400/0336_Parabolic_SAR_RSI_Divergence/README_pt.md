# Parabolic SAR RSI Divergence

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Todos os indicadores e janelas estatísticas secundárias devem estar formados. SMA e SD incluem a amostra atual; SD é o desvio padrão populacional. Velas repetidas ou antigas são ignoradas.

```text
s=SAR(SarAccelerationFactor,SarMaxAccelerationFactor); r=RSI(RsiPeriod)
div=divergence(H,L,r,DivergenceLookback)

L_entry: div > 0 AND C > s AND r < RsiOverbought
S_entry: div < 0 AND C < s AND r > RsiOversold
X_L: C < s OR r >= RsiOverbought
X_S: C > s OR r <= RsiOversold
```

A divergência compara duas janelas anteriores disjuntas de DivergenceLookback velas, sem a vela atual. Uma mínima menor com oscilador maior nessa mínima é altista; uma máxima maior com oscilador menor é baixista. Empates usam o extremo anterior; a divergência altista tem prioridade.

Um sinal contrário elegível reverte toda a posição executada para o alvo Volume oposto com uma ordem a mercado. Caso contrário, as regras de saída zeram a posição. Ordens pendentes bloqueiam novos envios; entradas exigem permissão para negociar.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

`CooldownBars`

A proteção nativa local usa o preço real executado, monitora bid/ask e encerra toda a posição a mercado. SL e TP abaixo estão em percentuais; sem TP não há alvo de lucro.

```text
SL = 1 %
TP = 2 %
```

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `SarAccelerationFactor` | `0.02m` |
| `SarMaxAccelerationFactor` | `0.2m` |
| `RsiPeriod` | `14` |
| `RsiOversold` | `30m` |
| `RsiOverbought` | `70m` |
| `CooldownBars` | `24` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |
| `DivergenceLookback` | `5` |

## Código-fonte

[C#](CS/ParabolicSarRsiDivergenceStrategy.cs) | [Python](PY/parabolic_sar_rsi_divergence_strategy.py)
