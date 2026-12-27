# Seasonality Adjusted Momentum

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

SeasonalityHistoryFile é obrigatório: CSV UTF-8 com cabeçalho SecurityId,Month,Open,Close. Month usa yyyy-MM, ponto decimal e preços positivos. Meses duplicados do instrumento escolhido ou linhas inválidas impedem a inicialização; outros instrumentos são ignorados. S calcula a média dos retornos do mesmo mês em anos anteriores dentro de SeasonalityLookbackYears=10, com no mínimo MinimumSeasonalSamples=2, excluindo ano atual e futuro. O limite 0.5 está em pontos percentuais. Momentum deve se formar antes de alimentar sua SMA; sem histórico sazonal suficiente não entra. Todas as decisões de sinal, inclusive saídas, respeitam a pausa de 120 velas após ordem de sinal; o stop nativo local separado de 2% continua ativo. Forneça observações mensais reais, não uma tabela fixa de notas sazonais.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
M[t] = C[t] - C[t−MomentumPeriod]
A = SMA(M,MomentumPeriod)
S = mean(100 × (Close_month/Open_month - 1))
G_L = S ≥ SeasonalityThreshold
G_S = S ≤ -SeasonalityThreshold

L: G_L ∧ M > A
S: G_S ∧ M < A
X_L: ¬G_L ∨ M < A
X_S: ¬G_S ∨ M > A
```

A entrada exige posição zerada e permissão de negociação. Cada ordem a mercado ajusta a posição efetivamente executada para +Volume, -Volume ou zero; uma ordem pendente impede novo envio.

O stop nativo local usa o preço real executado e o percentual indicado abaixo. Monitora bid/ask e encerra toda a posição a mercado; o preço de execução pode diferir do gatilho. Não há alvo de lucro. `StopLossPercent`.

## Parâmetros padrão

```text
SeasonalityHistoryFile = CSV UTF-8 obrigatório
MinimumSeasonalSamples = 2
SeasonalityLookbackYears = 10
MomentumPeriod = 14
SeasonalityThreshold = 0.5
StopLossPercent = 2
CooldownBars = 120
CandleType = 5 min
```

## Código-fonte

[C#](CS/SeasonalityAdjustedMomentumStrategy.cs) | [Python](PY/seasonality_adjusted_momentum_strategy.py)
