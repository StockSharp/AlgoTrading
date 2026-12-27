# Supertrend Distance Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia mede separadamente as distâncias acima e abaixo do Supertrend. Entra quando a distância supera sua faixa e sai quando ela cai abaixo da média daquele lado.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Os indicadores e toda a janela estatística devem estar formados; a entrada exige desvio diferente de zero. A estatística inclui a amostra atual e usa desvio padrão populacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
D = C - SuperTrend(SupertrendPeriod, SupertrendMultiplier)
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

O stop de 2% permanece ativo mesmo quando a distância ainda supera a média. A proteção local usa o preço real de entrada, monitora as ofertas de compra e venda e encerra toda a posição a mercado. O preço de execução pode diferir do gatilho.

## Parâmetros padrão

```text
SupertrendPeriod = 10
SupertrendMultiplier = 3
LookbackPeriod = 20
DeviationMultiplier = 2
CandleType = 5 min
```

## Código-fonte

[C#](CS/SupertrendDistanceBreakoutStrategy.cs) | [Python](PY/supertrend_distance_breakout_strategy.py)
