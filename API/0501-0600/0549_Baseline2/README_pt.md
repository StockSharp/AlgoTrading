# Estratégia Baseline2

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia entra comprada quando o preço toca um suporte recente enquanto a EMA rápida está acima da EMA lenta e o RSI > 50. A entrada vendida ocorre ao tocar a resistência com a EMA rápida abaixo da EMA lenta e o RSI < 45. O volume deve estar acima de sua média e o ADX acima de 15. As saídas usam stop-loss e take profit baseados em ATR.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
support/resistance := min(L)/max(H) of prior SupportLength candles
filter := V>SMA(V,VolumeLength) && ADX(AdxLength)>15
L := filter && L<=support && fast_EMA>slow_EMA && RSI>50
S := filter && H>=resistance && fast_EMA<slow_EMA && RSI<45
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| FastEmaLength | 9 |
| SlowEmaLength | 21 |
| RsiLength | 14 |
| CooldownBars | 350 |
| CandleType | 1 min |
| SupportLength | 20 |
| VolumeLength | 20 |
| AdxLength | 14 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |
| TakeAtrMultiplier | 3 |

## Código-fonte

- [C#](CS/Baseline2Strategy.cs)
- [Python](PY/baseline2_strategy.py)
