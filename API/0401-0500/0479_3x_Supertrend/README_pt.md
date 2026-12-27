# Estratégia 3x Supertrend

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia **3x Supertrend** utiliza três bandas baseadas em ATR com diferentes períodos e multiplicadores.
Uma posição comprada é aberta quando o preço sobe acima de todas as três bandas e a banda rápida muda para
tendência de alta. A operação é fechada quando o preço cai abaixo de todas as bandas, sinalizando a perda do momentum de alta.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := SuperTrend_1 changes bearish->bullish && C>ST_1 && C>ST_2 && C>ST_3
S := false
X_L := C<ST_1 && C<ST_2 && C<ST_3
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| AtrPeriod1 | 11 |
| Factor1 | 1 |
| AtrPeriod2 | 12 |
| Factor2 | 2 |
| AtrPeriod3 | 13 |
| Factor3 | 3 |
| CooldownBars | 10 |

## Código-fonte

- [C#](CS/TripleSupertrendStrategy.cs)
- [Python](PY/triple_supertrend_strategy.py)
