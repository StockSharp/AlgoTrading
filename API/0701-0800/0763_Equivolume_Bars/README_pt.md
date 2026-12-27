# Equivolume Bars Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O denominador contém os volumes das Lookback velas anteriores e exclui a atual. Não entra com denominador zero nem em doji. A saída tem prioridade; a mesma vela não pode fechar e reabrir uma posição.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
V₋ = Σ(V[t−j], j=1..Lookback)
r = V[t] / V₋

L: r > VolumeThreshold ∧ C > O
S: r > VolumeThreshold ∧ C < O
X_L: r < VolumeThreshold ∨ C < O
X_S: r < VolumeThreshold ∨ C > O
```

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

```text
Lookback = 20
VolumeThreshold = 0.1
CandleType = 1 min
```

## Código-fonte

[C#](CS/EquivolumeBarsStrategy.cs) | [Python](PY/equivolume_bars_strategy.py)
