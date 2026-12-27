# Estratégia de MA Ponderada por Beta

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia Beta Weighted MA (BWMA) utiliza uma distribuição Beta para ponderar os preços recentes, produzindo uma média móvel cujo atraso e suavidade podem ser ajustados com os parâmetros alpha e beta. A estratégia entra em uma posição comprada quando o preço cruza acima da BWMA e em uma posição vendida quando o preço cruza abaixo.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
x[j] := (j+0.5)/Length
w[j] := x[j]^(Alpha-1)*(1-x[j])^(Beta-1)
BetaMA := sum(C[t-j]*w[j])/sum(w)
Alpha>0; Beta>0
L := cross_up(C,BetaMA)
S := cross_down(C,BetaMA)
opposite_signal => reverse_full_position
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| Length | 50 |
| Alpha | 3 |
| Beta | 3 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Código-fonte

- [C#](CS/BetaWeightedMaStrategy.cs)
- [Python](PY/beta_weighted_ma_strategy.py)
