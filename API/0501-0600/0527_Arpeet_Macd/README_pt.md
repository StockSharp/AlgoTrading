# Estratégia Arpeet MACD

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia Arpeet MACD opera cruzamentos de MACD com um filtro de linha zero. Um sinal comprado aparece quando a linha MACD cruza acima da linha de sinal enquanto permanece abaixo de zero. Um sinal vendido ocorre quando o MACD cruza abaixo da linha de sinal acima de zero.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
MACD := EMA(FastLength)-EMA(SlowLength)
signal := EMA(MACD,SignalLength)
L := cross_up(MACD,signal) && MACD<0
S := cross_down(MACD,signal) && MACD>0
opposite_signal => reverse_full_position_or_flat_during_cooldown
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 1 min |
| FastLength | 12 |
| SlowLength | 26 |
| SignalLength | 9 |
| CooldownBars | 350 |

## Código-fonte

- [C#](CS/ArpeetMacdStrategy.cs)
- [Python](PY/arpeet_macd_strategy.py)
