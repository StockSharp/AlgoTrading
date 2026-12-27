# Estratégia AI Volume

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A Estratégia AI Volume busca explosões repentinas de participação. Um pico de volume ocorre quando o volume atual supera sua EMA por um multiplicador dado. Se o pico se alinha com a EMA de preço de 50 períodos e a cor do candle, a estratégia entra nessa direção. Cada operação é fechada após um número fixo de barras.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
spike := V>EMA(V,VolumeEmaLength)*VolumeMultiplier
L := position=0 && spike && C>EMA(PriceEmaLength) && C>O
S := position=0 && spike && C<EMA(PriceEmaLength) && C<O
observed_holding_bars>=ExitBars => target=0
opposite_entry_signal_during_holding => hold
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 1 min |
| PriceEmaLength | 50 |
| VolumeEmaLength | 20 |
| VolumeMultiplier | 2 |
| ExitBars | 5 |
| CooldownBars | 15 |

## Código-fonte

- [C#](CS/AiVolumeStrategy.cs)
- [Python](PY/ai_volume_strategy.py)
