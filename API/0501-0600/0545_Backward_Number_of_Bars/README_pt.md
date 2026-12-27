# Estratégia de Número Retroativo de Barras

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

AnchorTime deve usar UTC; DateTime.MinValue captura o início da estratégia.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
anchor := AnchorTime=DateTime.MinValue ? startup_UTC : AnchorTime
inside := OpenTime in [anchor-BarCount*CandleType,anchor]
target := inside ? Volume : 0
!inside => target=0
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 1 min |
| BarCount | 50 |
| AnchorTime | DateTime.MinValue |

## Código-fonte

- [C#](CS/BackwardNumberOfBarsStrategy.cs)
- [Python](PY/backward_number_of_bars_strategy.py)
