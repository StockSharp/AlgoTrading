# Enhanced Market Structure Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Os extremos de oscilação excluem a vela atual. Uma varredura rompe um extremo anterior dentro da vela e fecha de volta. Direção EMA, RSI em relação a 50, sinal do histograma MACD, volume acima da média e amplitude mínima relativa ao ATR devem concordar.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
P_H = max(H[t−SwingLength .. t−1])
P_L = min(L[t−SwingLength .. t−1])
F = EMA(C,FastEmaPeriod)
Q = EMA(C,SlowEmaPeriod)
R = RSI(C,RsiPeriod)
M = MACD(MacdFast,MacdSlow) - Signal(MacdSignal)
A = ATR(AtrPeriod)
G = V > SMA(V,VolumePeriod) ∧ H-L ≥ MinimumAtrRatio × A

L: G ∧ (C > P_H ∨ (L < P_L ∧ C > P_L)) ∧ F > Q ∧ R > 50 ∧ M > 0
S: G ∧ (C < P_L ∨ (H > P_H ∧ C < P_H)) ∧ F < Q ∧ R < 50 ∧ M < 0
X_L: S ⇒ -Volume
X_S: L ⇒ +Volume
```

O sinal oposto leva a posição real ao Volume completo contrário; inverter +Volume para -Volume exige 2 × Volume. Sinais no mesmo sentido não aumentam a exposição.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

```text
SwingLength = 10
AtrPeriod = 14
RsiPeriod = 14
FastEmaPeriod = 12
SlowEmaPeriod = 26
MacdFast = 12
MacdSlow = 26
MacdSignal = 9
VolumePeriod = 20
MinimumAtrRatio = 0.5
CandleType = 1 h
```

## Código-fonte

[C#](CS/EnhancedMarketStructureStrategy.cs) | [Python](PY/enhanced_market_structure_strategy.py)
