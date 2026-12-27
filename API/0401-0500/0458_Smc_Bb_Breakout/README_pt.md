# Estratégia de Rompimento SMC BB

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia combina o rompimento das Bandas de Bollinger com mudanças de swing de Smart Money Concepts. Uma posição é aberta quando o preço cruza a Banda de Bollinger na direção de uma mudança de estrutura de mercado. Opcionalmente, a entrada requer uma vela de momentum com um corpo grande. As posições são fechadas em um movimento de retorno à banda média ou um rompimento além dos níveis de blocos de ordens recentes.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
BB := SMA(C,BbLength) +/- population_std(C,BbLength)*BbWidth
pivot_confirmation := SwingLength left_bars + SwingLength right_bars
structure := cross(C, last_confirmed_swing)
momentum := !IsMomentumFilterEnabled || abs(C-O)/(H-L) >= MomentumBodyPercent
L := cross_up(C,BB.upper) && structure=up && momentum
S := cross_down(C,BB.lower) && structure=down && momentum
bull_block := low(last_bear_candle_before_structure_break)
bear_block := high(last_bull_candle_before_structure_break)
X_L := C < BB.middle || C < bull_block
X_S := C > BB.middle || C > bear_block
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| BbLength | 34 |
| BbWidth | 2 |
| MomentumBodyPercent | 0.5 |
| CooldownBars | 10 |
| SwingLength | 2 |
| IsMomentumFilterEnabled | true |

## Código-fonte

- [C#](CS/SmcBbBreakoutStrategy.cs)
- [Python](PY/smc_bb_breakout_strategy.py)
