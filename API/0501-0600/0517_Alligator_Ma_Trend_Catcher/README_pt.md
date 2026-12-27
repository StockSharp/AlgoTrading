# Estratégia Alligator + MA Trend Catcher

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia combina o Alligator de Bill Williams com um filtro de tendência EMA de 200 períodos. Uma posição comprada é aberta quando o preço está acima da linha de tendência e as linhas do Alligator (lábios, dentes, mandíbula) estão alinhadas para cima. Uma posição vendida é aberta quando o preço está abaixo da linha de tendência e as linhas do Alligator estão alinhadas para baixo. As posições são fechadas quando ocorre o alinhamento oposto.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
median := (H+L)/2
jaw/teeth/lips := shifted_SMMA(median, respective_length, respective_shift)
L := lips>teeth>jaw && C>EMA(TrendlineLength)
S := lips<teeth<jaw && C<EMA(TrendlineLength)
X_L := lips<teeth<jaw
X_S := lips>teeth>jaw
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| JawLength | 13 |
| TeethLength | 8 |
| LipsLength | 5 |
| TrendlineLength | 200 |
| CandleType | 30 min |
| CooldownBars | 30 |
| JawShift | 8 |
| TeethShift | 5 |
| LipsShift | 3 |

## Código-fonte

- [C#](CS/AlligatorMaTrendCatcherStrategy.cs)
- [Python](PY/alligator_ma_trend_catcher_strategy.py)
