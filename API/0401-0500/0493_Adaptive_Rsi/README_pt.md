# Estratégia RSI Adaptativo

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia RSI Adaptativo deriva um coeficiente de suavização do Índice de Força Relativa. Quando o RSI se desvia do nível neutro de 50, o coeficiente aumenta, fazendo com que o RSI adaptativo siga o preço mais de perto. Perto de 50, o coeficiente diminui e a curva se suaviza. Uma posição comprada é aberta quando o RSI adaptativo vira para cima, enquanto uma posição vendida é aberta quando ele vira para baixo.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
a := abs(RSI(Length)-50)/50
A[first_formed_RSI] := C
A[t] := a*C[t]+(1-a)*A[t-1]
L := slope[t-1]<=0 && slope[t]>0
S := slope[t-1]>=0 && slope[t]<0
opposite_slope_signal => reverse_full_position
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| Length | 14 |
| CooldownBars | 15 |

## Código-fonte

- [C#](CS/AdaptiveRsiStrategy.cs)
- [Python](PY/adaptive_rsi_strategy.py)
