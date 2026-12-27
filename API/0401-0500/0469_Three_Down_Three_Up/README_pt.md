# Estratégia Three Down Three Up

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia compra após um número especificado de fechamentos consecutivos em baixa e fecha a posição após uma sequência de fechamentos em alta. Um filtro EMA opcional permite entradas somente quando o preço está acima da média móvel.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := consecutive_falling_closes>=BuyTrigger && (!IsEmaFilterEnabled || C>EMA(EmaLength))
S := false
X_L := consecutive_rising_closes>=SellTrigger
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| BuyTrigger | 3 |
| SellTrigger | 3 |
| EmaLength | 200 |
| CooldownBars | 12 |
| IsEmaFilterEnabled | true |

## Código-fonte

- [C#](CS/ThreeDownThreeUpStrategy.cs)
- [Python](PY/three_down_three_up_strategy.py)
