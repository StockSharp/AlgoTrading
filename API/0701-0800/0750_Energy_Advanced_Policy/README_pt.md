# Energy Advanced Policy Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O filtro usa NewsSentiment manual. A detecção opcional é uma heurística local de preço e volume: uma variação forte com volume acima da média das BbLength velas anteriores substitui o sentimento pelo sinal da variação. Não baixa notícias nem identifica eventos políticos externos.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
F = EMA(C,FastLength)
Q = EMA(C,SlowLength)
R = RSI(C,RsiLength)
P = SMA(C,BbLength)
W = 200 × BbMult × SD(C,BbLength) / P
V₋ = mean(V[t−BbLength .. t−1])
Δ = 100 × (C[t]/C[t−1] - 1)
s = NewsSentiment
IsPolicyDetectionEnabled ∧ V > PolicyVolumeThreshold × V₋ ∧ |Δ| > PolicyPriceThreshold ⇒ s = sign(Δ)

L: F > Q ∧ R < RsiOverbought ∧ P > 0 ∧ W > BbSqueezePercent ∧ (¬IsNewsFilterEnabled ∨ s > 0)
S: —
X_L: R > RsiOverbought ∨ F ≤ Q
X_S: —
```

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

```text
FastLength = 21
SlowLength = 55
RsiLength = 14
RsiOverbought = 70
BbLength = 20
BbMult = 2
BbSqueezePercent = 1
NewsSentiment = 0
IsNewsFilterEnabled = false
IsPolicyDetectionEnabled = false
PolicyVolumeThreshold = 2
PolicyPriceThreshold = 1
CandleType = 1 min
```

## Código-fonte

[C#](CS/EnergyAdvancedPolicyStrategy.cs) | [Python](PY/energy_advanced_policy_strategy.py)
