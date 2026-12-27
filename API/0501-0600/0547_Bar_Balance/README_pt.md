# Estratégia de Equilíbrio de Barras

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia mede o equilíbrio entre os movimentos de alta e de baixa dentro de cada vela. Um equilíbrio positivo sugere que os compradores dominam a barra, enquanto um equilíbrio negativo aponta para pressão vendedora.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
balance := H=L ? 0 : (C-O)/(H-L)
average := SMA(balance,BalanceLength)
L := balance>0 && average>0
S := balance<0 && average<0
opposite_signal => reverse_full_position
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CooldownBars | 350 |
| CandleType | 1 min |
| BalanceLength | 20 |

## Código-fonte

- [C#](CS/BarBalanceStrategy.cs)
- [Python](PY/bar_balance_strategy.py)
