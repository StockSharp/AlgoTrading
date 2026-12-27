# Volatility Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia divide a variação do preço pelo ATR para medir o movimento em unidades de volatilidade recente. A entrada acompanha a direção do rompimento.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Somente novas velas concluídas são processadas. Os indicadores e toda a janela estatística devem estar formados; a entrada exige desvio diferente de zero. A estatística inclui a amostra atual e usa desvio padrão populacional.

```text
n = LookbackPeriod
k = DeviationMultiplier
x[t] = (C[t] - C[t−MomentumPeriod]) / ATR(AtrPeriod)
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

O stop móvel segue a máxima desde a compra ou a mínima desde a venda a descoberto. `StopLoss` tem valor padrão de 2 unidades de preço e aceita percentuais. Ao disparar, encerra toda a posição a mercado.

## Parâmetros padrão

```text
MomentumPeriod = 14
AtrPeriod = 14
LookbackPeriod = 20
DeviationMultiplier = 2
StopLoss = new Unit(2, UnitTypes.Absolute)
CandleType = 5 min
```

## Código-fonte

[C#](CS/VolatilityAdjustedMomentumStrategy.cs) | [Python](PY/volatility_adjusted_momentum_strategy.py)
