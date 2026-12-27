# Estratégia Avançada de Cruzamento de EMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia vai comprado quando uma EMA de curto prazo cruza acima de uma EMA de longo prazo, filtrando sinais com ATR normalizado, força de tendência ADX e uma verificação de direção do SuperTrend. Os níveis de stop-loss e take-profit se adaptam com base na força do USD inferida a partir de uma EMA de 50 períodos.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
bull_regime := C>=EMA(RegimeEmaLength)
nATR := 100*ATR(AtrLength)/C
threshold := bull_regime ? BullAtrThreshold : BearAtrThreshold
L := cross_up(EMA(EmaShortLength),EMA(EmaLongLength)) && C>SuperTrend && nATR>threshold
S := false
stop := E*(1-entry_regime_stop_percent/100)
take := E*(1+entry_regime_take_percent/100)
X_L := C<=stop || C>=take || (holding_bars>=MinimumHoldBars && (opposite_EMA_cross || ADX>AdxHighLevel))
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| EmaShortLength | 8 |
| EmaLongLength | 20 |
| AdxPeriod | 14 |
| AdxHighLevel | 20 |
| CooldownBars | 10 |
| AtrLength | 14 |
| SupertrendLength | 10 |
| SupertrendMultiplier | 3 |
| RegimeEmaLength | 50 |
| BullAtrThreshold | 0.1 |
| BearAtrThreshold | 0.2 |
| MinimumHoldBars | 3 |
| BullStopPercent | 1 |
| BullTakePercent | 2 |
| BearStopPercent | 2 |
| BearTakePercent | 3 |

## Código-fonte

- [C#](CS/AdvancedEmaCrossStrategy.cs)
- [Python](PY/advanced_ema_cross_strategy.py)
