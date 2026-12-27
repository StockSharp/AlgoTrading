# Estratégia de Reversão BTC Chop

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia negocia reversões de curto prazo em BTC quando o preço testa as bandas ATR e o momentum muda, combinando EMA, ATR, RSI, histograma MACD e um filtro de pico de volume.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
histogram := MACD(MacdFast,MacdSlow)-EMA(MACD,MacdSignal)
sell_pressure := H=L ? 0 : V*(H-C)/(H-L)
L := L<EMA-ATR*AtrMultiplier && RSI<RsiOversold && histogram>histogram[-1] && C>O && sell_pressure<=SMA(V,VolumeLength)*SellSpikeMultiplier
S := H>EMA+ATR*AtrMultiplier && RSI>RsiOverbought && histogram<histogram[-1] && C<O
native_local_take := TakeProfitPercent% of actual_entry
native_local_stop := StopLossPercent% of actual_entry
protection_order := market(full_actual_position)
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

O volume de pressão vendedora é estimado pela vela com V*(H-C)/(H-L), sem fluxo externo de ordens.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| EmaPeriod | 23 |
| AtrLength | 55 |
| AtrMultiplier | 4.4 |
| RsiLength | 9 |
| RsiOverbought | 68 |
| RsiOversold | 28 |
| MacdFast | 14 |
| MacdSlow | 44 |
| MacdSignal | 3 |
| TakeProfitPercent | 0.75 |
| StopLossPercent | 0.4 |
| CandleType | 5 min |
| VolumeLength | 16 |
| SellSpikeMultiplier | 1.5 |

## Código-fonte

- [C#](CS/BtcChopReversalStrategy.cs)
- [Python](PY/btc_chop_reversal_strategy.py)
