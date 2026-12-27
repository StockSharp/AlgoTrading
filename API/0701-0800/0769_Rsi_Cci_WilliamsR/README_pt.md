# RSI CCI Williams %R

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Os três osciladores devem cumprir seus limites na mesma vela concluída. Entra somente a partir de zero. Alvo e stop nativos locais protegem execuções reais via bid/ask com saída a mercado; os padrões são 2% de lucro, 1% de perda e velas de 45 minutos. Condições contrárias não invertem por si só uma posição aberta.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
R = RSI(C,RsiPeriod)
K = CCI(CciPeriod)
W = WilliamsR(WilliamsRPeriod)

L: R < RsiOversold ∧ K < CciOversold ∧ W < WilliamsOversold
S: R > RsiOverbought ∧ K > CciOverbought ∧ W > WilliamsOverbought
X_L: bid ≤ E×(1-StopLossPercent/100) ∨ bid ≥ E×(1+TakeProfitPercent/100)
X_S: ask ≥ E×(1+StopLossPercent/100) ∨ ask ≤ E×(1-TakeProfitPercent/100)
```

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

## Parâmetros padrão

```text
RsiPeriod = 14
CciPeriod = 20
WilliamsRPeriod = 14
RsiOversold = 30
RsiOverbought = 70
CciOversold = -100
CciOverbought = 100
WilliamsOversold = -80
WilliamsOverbought = -20
TakeProfitPercent = 2
StopLossPercent = 1
CandleType = 45 min
```

## Código-fonte

[C#](CS/RsiCciWilliamsRStrategy.cs) | [Python](PY/rsi_cci_williams_r_strategy.py)
