# Estratégia MA + BB + SuperTrend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia combina um cruzamento de médias móveis com a confirmação do SuperTrend
e utiliza as Bollinger Bands para saídas. Uma posição comprada é aberta quando a
MA de sinal cruza acima da MA base e o preço está acima da linha SuperTrend. Posições
vendidas são abertas no cruzamento oposto sob um SuperTrend de baixa. As posições são
fechadas quando o preço toca a Bollinger Band distante ou quando o preço cruza o
SuperTrend na direção oposta.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
slow_length := round_away(FastMaLength*MaRatio)
L := cross_up(SMA(FastMaLength),SMA(slow_length)) && C>SuperTrend
S := cross_down(SMA(FastMaLength),SMA(slow_length)) && C<SuperTrend
X_L := H>=BB.upper || SuperTrend=bearish
X_S := L<=BB.lower || SuperTrend=bullish
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| FastMaLength | 89 |
| BbLength | 30 |
| SupertrendPeriod | 20 |
| SupertrendFactor | 4 |
| CooldownBars | 10 |
| MaRatio | 1.08 |
| BbWidth | 3 |

## Código-fonte

- [C#](CS/MaBbSupertrendStrategy.cs)
- [Python](PY/ma_bb_supertrend_strategy.py)
