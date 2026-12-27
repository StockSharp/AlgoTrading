# Volatility Cluster Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Toda a estatística móvel inclui a vela de sinal; ATR usa suavização Wilder da amplitude verdadeira. A partir de zero exige simultaneamente alta volatilidade e rompimento de banda. Fixa fechamento e ATR do sinal para o stop, sem movê-lo com a volatilidade posterior. CooldownBars=60 bloqueia entradas após ordem de sinal, mantendo todas as saídas ativas; não há alvo nem stop móvel.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
M = SMA(C,PriceAvgPeriod)
σ = SD(C,PriceAvgPeriod)
A = ATR(AtrPeriod)
G = A ≥ 1.15 × SMA(A,2×AtrPeriod)
U = M + StdDevMultiplier × σ
D = M - StdDevMultiplier × σ
P_SL_long = C[t₀] - StopMultiplier × A[t₀]
P_SL_short = C[t₀] + StopMultiplier × A[t₀]

L: G ∧ A > 0 ∧ C ≥ U
S: G ∧ A > 0 ∧ C ≤ D
X_L: C ≤ M ∨ ¬G ∨ C ≤ P_SL_long
X_S: C ≥ M ∨ ¬G ∨ C ≥ P_SL_short
```

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

Os níveis de saída são verificados apenas no fechamento de velas concluídas. Toda a posição real é encerrada a mercado; um toque intravela não basta e não garante execução no nível.

## Parâmetros padrão

```text
PriceAvgPeriod = 20
AtrPeriod = 14
StdDevMultiplier = 2
StopMultiplier = 2
CooldownBars = 60
CandleType = 5 min
```

## Código-fonte

[C#](CS/VolatilityClusterBreakoutStrategy.cs) | [Python](PY/volatility_cluster_breakout_strategy.py)
