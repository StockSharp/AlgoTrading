# Estratégia de MA Ajustável e Extremidades Alternadas

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia usa Bandas de Bollinger para emular a Média Móvel Ajustável com extremidades alternadas. Uma posição comprada é aberta quando o preço rompe acima da banda superior, enquanto uma posição vendida é aberta quando o preço cai abaixo da banda inferior. O estado de ultrapassagem alterna, evitando operações consecutivas na mesma direção.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := cross_up(H,BB.upper) && last_signal!=L
S := !L && cross_down(L,BB.lower) && last_signal!=S
last_signal := alternating_signal_state
opposite_signal => reverse_full_position
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| Length | 50 |
| Multiplier | 2 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Código-fonte

- [C#](CS/AdjustableMaAlternatingExtremitiesStrategy.cs)
- [Python](PY/adjustable_ma_alternating_extremities_strategy.py)
