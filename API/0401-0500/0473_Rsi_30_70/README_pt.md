# Estratégia RSI 30-70

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia simples de momentum utiliza o Índice de Força Relativa (RSI) para identificar zonas de sobrevenda e sobrecompra. Quando o RSI cai abaixo do nível de sobrevenda, uma posição comprada é aberta. A operação é encerrada assim que o RSI sobe acima do limiar de sobrecompra. O sistema opera em um único período e não toma posições vendidas.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := RSI(RsiLength)<RsiOversold
S := false
X_L := RSI(RsiLength)>RsiOverbought
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| RsiLength | 14 |
| RsiOverbought | 70 |
| RsiOversold | 30 |
| CooldownBars | 10 |

## Código-fonte

- [C#](CS/Rsi3070Strategy.cs)
- [Python](PY/rsi_30_70_strategy.py)
