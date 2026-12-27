# Estratégia Avançada de Gerenciamento de Posições

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia entra no cruzamento de EMA e gerencia posições usando três níveis de take-profit e um trailing stop opcional.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
position=0 && cross_up(EMA(FastLength),EMA(SlowLength)) => target=Volume
position=0 && cross_down(EMA(FastLength),EMA(SlowLength)) => target=-Volume
Q := initial_quantity
q1 := floor_step(Q*FirstExitFraction); q2 := floor_step(Q*SecondExitFraction)
TP1 => remaining=Q-q1
TP2 => remaining=Q-q1-q2
TP3 || stop_loss || optional_trailing => remaining=0
E := actual_average_entry
order_quantity := floor_step(min(abs(target-position),MaxVolume))
next_chunk_requires := terminal_order && recorded_fills>=order.Volume-order.Balance
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

As etapas de lucro usam o alvo inicial. Cada ordem respeita MaxVolume; execuções parciais terminais preservam o alvo restante e a proteção.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| FastLength | 10 |
| SlowLength | 20 |
| TakeProfitPercent | 3 |
| StopLossPercent | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |
| TakeProfit2Percent | 6 |
| TakeProfit3Percent | 9 |
| FirstExitFraction | 0.3333333333333333333333333333 |
| SecondExitFraction | 0.3333333333333333333333333333 |
| TrailingPercent | 0 |

## Código-fonte

- [C#](CS/AdvancedPositionManagementStrategy.cs)
- [Python](PY/advanced_position_management_strategy.py)
