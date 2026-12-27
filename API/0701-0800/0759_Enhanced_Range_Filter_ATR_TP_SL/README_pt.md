# Enhanced Range Filter Strategy with ATR TP/SL

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O filtro adaptativo inicia no fechamento após a formação das duas EMA do intervalo. A entrada exige cruzamento e todos os filtros de volume, RSI, EMA e ATR. As distâncias ATR ficam fixas no sinal; stop e alvo partem da execução média real. São verificações no fechamento, não stops nativos intravela.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
d[t] = |C[t]-C[t−1]|
r[t] = RangeMultiplier × EMA(EMA(d,RangePeriod),2×RangePeriod−1)
f[t] = C[t] > f[t−1] ? max(f[t−1],C[t]-r[t]) : min(f[t−1],C[t]+r[t])
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ RsiLower ≤ RSI(C,RsiPeriod) ≤ RsiUpper ∧ A > MinimumAtrRatio × SMA(A,AtrAveragePeriod)
D_SL = StopLossMultiplier × A[t₀]
D_TP = TakeProfitMultiplier × A[t₀]

L: G ∧ C[t−1] ≤ f[t−1] ∧ C[t] > f[t] ∧ EMA(C,FastEmaPeriod) > EMA(C,SlowEmaPeriod)
S: G ∧ C[t−1] ≥ f[t−1] ∧ C[t] < f[t] ∧ EMA(C,FastEmaPeriod) < EMA(C,SlowEmaPeriod)
X_L: C ≤ E - D_SL ∨ C ≥ E + D_TP
X_S: C ≥ E + D_SL ∨ C ≤ E - D_TP
```

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

Os níveis de saída são verificados apenas no fechamento de velas concluídas. Toda a posição real é encerrada a mercado; um toque intravela não basta e não garante execução no nível.

## Parâmetros padrão

```text
RangePeriod = 20
RangeMultiplier = 2
AtrPeriod = 14
RsiPeriod = 14
RsiLower = 40
RsiUpper = 60
FastEmaPeriod = 9
SlowEmaPeriod = 21
VolumePeriod = 20
AtrAveragePeriod = 20
MinimumAtrRatio = 1
TakeProfitMultiplier = 3
StopLossMultiplier = 1.5
CandleType = 1 min
```

## Código-fonte

[C#](CS/EnhancedRangeFilterAtrTpSlStrategy.cs) | [Python](PY/enhanced_range_filter_atr_tp_sl_strategy.py)
