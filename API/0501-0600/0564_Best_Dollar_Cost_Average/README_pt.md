# Estratégia de Custo Médio em Dólares Otimizado

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia acumula uma posição investindo uma quantia fixa de capital em intervalos regulares entre datas de início e fim definidas pelo usuário. Cada compra ocorre ao preço de fechamento do período selecionado independentemente do preço, implementando uma abordagem clássica de custo médio em dólares.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
period := Daily | ISO_Monday_Weekly | Calendar_Monthly
StartDate<=UTC_date<=EndDate && not_bought(period) => buy floor_step(AmountPerPeriod/C)
hold_accumulated_position := true
automatic_sell := false
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

O intervalo padrão é histórico. Ajuste StartDate e EndDate para outro período; as compras seguem o calendário e são mantidas.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 5 min |
| AmountPerPeriod | 100 |
| Interval | "Weekly" |
| StartDate | new DateTime(2018, 1, 1, 0, 0, 0, DateTimeKind.Utc) |
| EndDate | new DateTime(2020, 1, 28, 0, 0, 0, DateTimeKind.Utc) |

## Código-fonte

- [C#](CS/BestDollarCostAverageStrategy.cs)
- [Python](PY/best_dollar_cost_average_strategy.py)
