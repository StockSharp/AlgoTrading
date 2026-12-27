# Estratégia 80-20

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia detecta velas onde o preço fecha nos 20% superiores ou inferiores da sessão. Um sinal de alta ocorre quando o fechamento está dentro do quinto superior e a abertura está dentro do quinto inferior do intervalo. Um sinal de baixa ocorre quando a abertura está dentro do quinto superior e o fechamento está dentro do quinto inferior. A abordagem visa capturar reversões rápidas a partir de fechamentos extremos de velas.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := O<=L+(H-L)*RangePercent && C>=H-(H-L)*RangePercent
S := O>=H-(H-L)*RangePercent && C<=L+(H-L)*RangePercent
H=L => no_signal
opposite_signal => reverse_full_position
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| RangePercent | 0.2 |
| CooldownBars | 10 |

## Código-fonte

- [C#](CS/EightyTwentyStrategy.cs)
- [Python](PY/eighty_twenty_strategy.py)
