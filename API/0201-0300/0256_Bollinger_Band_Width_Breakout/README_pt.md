# Bollinger Band Width Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia rompimentos estatísticos de Bollinger Bands; as fórmulas definem a direção e as saídas.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Os indicadores e toda a janela estatística devem estar formados; a entrada exige desvio diferente de zero. A estatística inclui a amostra atual e usa desvio padrão populacional.

```text
n = AvgPeriod
k = Multiplier
P = SMA(C, BollingerLength)
x = 2 × BollingerDeviation × SD(C, BollingerLength)
ATR₀ = ATR(BollingerLength)[t₀]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > P
S: x > B+ ∧ C < P
X_L: x ≤ μ ∨ C ≤ E - StopMultiplier × ATR₀
X_S: x ≤ μ ∨ C ≥ E + StopMultiplier × ATR₀
```

n e k são os parâmetros de janela e multiplicador abaixo.

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

A distância ATR fica fixa no sinal de entrada. O stop é calculado a partir do preço médio real executado, verificado no fechamento das velas e executado a mercado; não é móvel. Não há alvo de lucro.

## Parâmetros padrão

```text
BollingerLength = 20
BollingerDeviation = 2.0
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopMultiplier = 2
```

## Código-fonte

[C#](CS/BollingerWidthBreakoutStrategy.cs) | [Python](PY/bollinger_band_width_breakout_strategy.py)
