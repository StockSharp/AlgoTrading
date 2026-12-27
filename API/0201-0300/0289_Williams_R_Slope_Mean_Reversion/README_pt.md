# Williams R Slope Mean Reversion

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia o retorno de Williams %R à faixa móvel de desvio; as fórmulas definem a direção e as saídas.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Os indicadores e toda a janela estatística devem estar formados; a entrada exige desvio diferente de zero. A estatística inclui a amostra atual e usa desvio padrão populacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
I[t] = WilliamsR(WilliamsRPeriod)
x[t] = I[t] - I[t−1]
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ
R−[t] = (x[t−1] < B−[t−1]) ∧ (x[t] ≥ B−[t])
R+[t] = (x[t−1] > B+[t−1]) ∧ (x[t] ≤ B+[t])

L: R− ∧ I ≤ LongWilliamsLevel
S: R+ ∧ I ≥ ShortWilliamsLevel
X_L: x ≥ μ
X_S: x ≤ μ
```

n e k são os parâmetros de janela e multiplicador abaixo. R− / R+ representam o retorno de baixo / de cima da banda anterior para a faixa atual, não uma entrada enquanto o extremo persiste.

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

Após uma ordem de sinal, CooldownBars bloqueia novas entradas por esse número de amostras formadas seguintes. As saídas por sinal e a proteção nativa continuam ativas na pausa.

O stop nativo local usa o preço real executado e o percentual indicado abaixo. Monitora bid/ask e encerra toda a posição a mercado; o preço de execução pode diferir do gatilho. Não há alvo de lucro. `StopLossPercent`.

## Parâmetros padrão

```text
WilliamsRPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLossPercent = 2
CooldownBars = 1200
LongWilliamsLevel = -80
ShortWilliamsLevel = -20
CandleType = 5 min
```

## Código-fonte

[C#](CS/WilliamsRSlopeMeanReversionStrategy.cs) | [Python](PY/williams_r_slope_mean_reversion_strategy.py)
