# Enhanced Ichimoku Cloud Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O intervalo de datas é inclusivo e deve usar UTC. Tenkan/Kijun usam janelas atuais; a nuvem usa janelas encerradas Displacement barras antes, e o rompimento compara a máxima de uma única vela BreakoutLookback barras atrás. O padrão diário exige 252 velas. O arquivo de um mês não permite essa formação; testes próprios usam um perfil explicitamente mais curto e verificam os padrões separadamente. Abre apenas posições compradas.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
mid(n,t) = (max(H[t−n+1..t]) + min(L[t−n+1..t])) / 2
T = mid(ConversionPeriods,t)
K = mid(BasePeriods,t)
A = (mid(ConversionPeriods,t−Displacement) + mid(BasePeriods,t−Displacement)) / 2
B = mid(LaggingSpan2Periods,t−Displacement)
F = EMA(C,EmaPeriod)
active = StartDate ≤ OpenTime ≤ EndDate

L: active ∧ T > K ∧ A > B ∧ C > H[t−BreakoutLookback] ∧ C > F
S: —
X_L: ¬active ∨ T < K
X_S: —
```

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

```text
ConversionPeriods = 7
BasePeriods = 211
LaggingSpan2Periods = 120
Displacement = 41
EmaPeriod = 171
BreakoutLookback = 25
StartDate = 2018-01-01 UTC
EndDate = 2069-12-31 UTC
CandleType = 1 d
```

## Código-fonte

[C#](CS/EnhancedIchimokuCloudStrategy.cs) | [Python](PY/enhanced_ichimoku_cloud_strategy.py)
