# Engulfing & Pin Bar Breakout Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A vela imediatamente anterior é o sinal; apenas o fechamento seguinte concluído confirma o rompimento de sua máxima/mínima. O pin bar tem corpo não nulo, uma sombra de pelo menos dois corpos e a outra não maior que o corpo. O engolfo compara corpos opostos e inclui limites iguais. O stop permanece no extremo contrário do sinal; o alvo usa o risco do preço médio real de entrada: por padrão 5R na compra e 4R na venda.

RiskPercent é uma fração do capital: 0.02 significa 2%. O tamanho usa Portfolio.CurrentValue e a distância do fechamento confirmador ao stop do sinal, é limitado por Volume e arredondado para baixo por VolumeStep. Tamanho zero não gera ordem; um salto na execução pode alterar o risco real.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
b = |C - O| > 0
w− = min(C,O) - L
w+ = H - max(C,O)
Pin+ = w− ≥ 2b ∧ w+ ≤ b
Pin− = w+ ≥ 2b ∧ w− ≤ b
Engulf+ = C[t−1] < O[t−1] ∧ C > O ∧ O ≤ C[t−1] ∧ C ≥ O[t−1]
Engulf− = C[t−1] > O[t−1] ∧ C < O ∧ O ≥ C[t−1] ∧ C ≤ O[t−1]
D = |E - P_stop|
Q = floor(min(Volume, Cash × RiskPercent / |C - P_stop|) / VolumeStep) × VolumeStep

L: (Pin+ ∨ Engulf+)[t−1] ∧ C[t] > H[t−1]
S: (Pin− ∨ Engulf−)[t−1] ∧ C[t] < L[t−1]
X_L: C ≤ L_signal ∨ C ≥ E + LongProfitRatio × D
X_S: C ≥ H_signal ∨ C ≤ E - ShortProfitRatio × D
```

Os níveis de saída são verificados apenas no fechamento de velas concluídas. Toda a posição real é encerrada a mercado; um toque intravela não basta e não garante execução no nível.

## Parâmetros padrão

```text
LongProfitRatio = 5
ShortProfitRatio = 4
RiskPercent = 0.02
CandleType = 1 min
```

## Código-fonte

[C#](CS/EngulfingPinBarBreakoutStrategy.cs) | [Python](PY/engulfing_pin_bar_breakout_strategy.py)
