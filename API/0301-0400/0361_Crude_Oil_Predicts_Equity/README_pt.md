# Crude Oil Predicts Equity

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia aplica as regras de velas concluídas abaixo em C# e Python.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L_entry / S_entry abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
m=OilClose[t]/OilClose[t-Lookback]-1 over completed oil-role candles
selected=Security if m>0 else CashEtfSecurityId
budget=max(Portfolio.CurrentValue,0)
target[selected]=floor(budget/C[selected]/VolumeStep[selected])*VolumeStep[selected]
target[other roles]=0

L_entry: once per UTC month after Lookback+1 synchronized closed candles
S_entry: none
X_L: liquidate the outgoing equity/cash ETF holding
X_S: none
```

Security é o instrumento de ações, OilSecurityId a série de sinal de petróleo e CashEtfSecurityId o ETF defensivo negociável. Configure dados reais com preços USD e metadados de volume. IDs podem coincidir e são assinados apenas uma vez. Petróleo estável ou em queda escolhe o ETF defensivo. A rotação é mensal após o período completo, sem filtro SMA adicional de ações.

Os alvos são fixados uma vez por mês UTC após todos os instrumentos distintos concluírem velas do mesmo instante. Passos e mínimos nativos são respeitados. A liquidação ignora MinTradeUsd; outros ajustes menores são omitidos. Todas as ordens pendentes são registradas antes do envio; reduções precedem compras e execuções posteriores completam o alvo. A alocação é apenas comprada, sem stop ou alvo separados.

## Parâmetros padrão

| Parâmetro | Valor |
|---|---|
| `OilSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `CashEtfSecurityId` | `Paths.HistoryDefaultSecurity2` |
| `Lookback` | `20` |
| `MinTradeUsd` | `200m` |
| `CandleType` | `TimeSpan.FromDays(1).TimeFrame()` |

## Código-fonte

[C#](CS/CrudeOilPredictsEquityStrategy.cs) | [Python](PY/crude_oil_predicts_equity_strategy.py)
