# Linhas de Tendência Baseadas em ATR

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia que constrói linhas de tendência baseadas em ATR a partir de pontos pivô e opera seus rompimentos.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
pivot_confirmation := PivotLength left_bars + PivotLength right_bars
slope := ATR[pivot]*AtrPercent/LookbackLength
resistance[t] := pivot_high-slope*(t-pivot_index)
support[t] := pivot_low+slope*(t-pivot_index)
L := cross_up(C,resistance) && t>confirmation_bar
S := cross_down(C,support) && t>confirmation_bar
opposite_breakout => reverse_full_position
IsWicksEnabled=false => pivot_extremes=max/min(O,C)
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 1 min |
| LookbackLength | 30 |
| AtrPercent | 1 |
| CooldownBars | 350 |
| IsWicksEnabled | true |
| PivotLength | 3 |

## Código-fonte

- [C#](CS/AtrBasedTrendlinesStrategy.cs)
- [Python](PY/atr_based_trendlines_strategy.py)
