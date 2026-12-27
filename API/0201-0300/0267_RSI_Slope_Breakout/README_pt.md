# RSI Slope Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia rompimentos estatísticos de RSI; as fórmulas definem a direção e as saídas.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Os indicadores e toda a janela estatística devem estar formados; a entrada exige desvio diferente de zero. A estatística inclui a amostra atual e usa desvio padrão populacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
I[t] = RSI(C, RsiPeriod)
x[t] = I[t] - I[t−1]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > 0 ∧ x > B+
S: x < 0 ∧ x < B−
X_L: x ≤ μ
X_S: x ≥ μ
```

n e k são os parâmetros de janela e multiplicador abaixo.

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

O stop nativo local usa o preço real executado e o percentual indicado abaixo. Monitora bid/ask e encerra toda a posição a mercado; o preço de execução pode diferir do gatilho. Não há alvo de lucro. `StopLossPercent`.

## Parâmetros padrão

```text
RsiPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CandleType = 5 min
```

## Código-fonte

[C#](CS/RsiSlopeBreakoutStrategy.cs) | [Python](PY/rsi_slope_breakout_strategy.py)
