# Divergence for Many Indicators v4 — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Sete indicadores votam divergências regulares em pivôs confirmados; dois votos confirmam e a proteção percentual tem prioridade.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
oscillators = [RSI, MACDHistogram, Stochastic, CCI, C-C[MomentumPeriod], OBV, MFI]
OBV += sign(C-prior(C))*V
MFI = 100*sum(positiveTypicalMoney)/(sum(positiveTypicalMoney)+sum(negativeTypicalMoney))
entry = count(agreeing regular divergence votes)>=MinDivergence
exit = adverse StopLossPercent || favorable TakeProfitPercent || opposite divergence
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 min` |
| `PivotLeft` | `5` |
| `PivotRight` | `5` |
| `MinDivergence` | `2` |
| `RsiPeriod` | `14` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `StochasticPeriod` | `14` |
| `CciPeriod` | `20` |
| `MomentumPeriod` | `10` |
| `MfiPeriod` | `14` |
| `TakeProfitPercent` | `4` |
| `StopLossPercent` | `2` |
