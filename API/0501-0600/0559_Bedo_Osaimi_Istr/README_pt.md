# Estratégia Bedo Osaimi Istr

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Uma estratégia simples de seguimento de tendência que compara médias móveis dos preços de fechamento e abertura. Uma posição comprada é aberta quando a média móvel do fechamento cruza acima da média móvel da abertura. A posição é invertida quando ocorre o cruzamento oposto.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := cross_up(SMA(C,MaLength),SMA(O,MaLength))
S := cross_down(SMA(C,MaLength),SMA(O,MaLength))
opposite_signal => reverse_full_position
forced_initial_order := false; hidden_percentage_protection := false
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 5 min |
| MaLength | 20 |

## Código-fonte

- [C#](CS/BedoOsaimiIstrStrategy.cs)
- [Python](PY/bedo_osaimi_istr_strategy.py)
