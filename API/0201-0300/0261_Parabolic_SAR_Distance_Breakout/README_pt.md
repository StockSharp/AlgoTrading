# Parabolic SAR Distance Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia rompimentos estatísticos de Parabolic SAR; as fórmulas definem a direção e as saídas.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Os indicadores e toda a janela estatística devem estar formados; a entrada exige desvio diferente de zero. A estatística inclui a amostra atual e usa desvio padrão populacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SAR(Acceleration, step=0.02, max=MaxAcceleration)
x+ = max(D,0)
x− = max(-D,0)
μ+,σ+ = mean(x+,n), SD(x+,n)
μ−,σ− = mean(x−,n), SD(x−,n)

L: D > 0 ∧ x+ > μ+ + k × σ+
S: D < 0 ∧ x− > μ− + k × σ−
X_L: x+ < μ+
X_S: x− < μ−
```

n e k são os parâmetros de janela e multiplicador abaixo.

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

```text
Acceleration = 0.02
MaxAcceleration = 0.2
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Código-fonte

[C#](CS/ParabolicSarDistanceBreakoutStrategy.cs) | [Python](PY/parabolic_sar_distance_breakout_strategy.py)
