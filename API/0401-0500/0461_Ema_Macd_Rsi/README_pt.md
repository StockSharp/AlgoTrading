# Estratégia EMA MACD RSI

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia que combina o filtro de tendência com EMA, cruzamentos de MACD e níveis de RSI.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
MACD := EMA(C,12)-EMA(C,26); signal := EMA(MACD,9)
L := EMA(FastEmaLength)>EMA(SlowEmaLength) && cross_up(MACD,signal) && RsiBuyLevel<RSI(RsiLength)<70
S := EMA(FastEmaLength)<EMA(SlowEmaLength) && cross_down(MACD,signal) && 30<RSI(RsiLength)<RsiSellLevel
opposite_signal => reverse_full_position
opposite_signal && entry_cooldown => target=0
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 5 min |
| FastEmaLength | 50 |
| SlowEmaLength | 200 |
| RsiLength | 14 |
| RsiBuyLevel | 45 |
| RsiSellLevel | 55 |
| CooldownBars | 10 |

## Código-fonte

- [C#](CS/EmaMacdRsiStrategy.cs)
- [Python](PY/ema_macd_rsi_strategy.py)
