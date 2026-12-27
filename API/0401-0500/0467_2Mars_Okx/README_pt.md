# Estratégia 2Mars OKX

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia combina um cruzamento de médias móveis com um filtro SuperTrend. As Bollinger Bands fornecem alvos de lucro enquanto um stop loss baseado em ATR limita o risco.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := cross_up(EMA(SignalLength),EMA(BasisLength)) && C>SuperTrend
S := cross_down(EMA(SignalLength),EMA(BasisLength)) && C<SuperTrend
X_L := H>=BB.upper || C<=E-entry_ATR*StopAtrMultiplier
X_S := L<=BB.lower || C>=E+entry_ATR*StopAtrMultiplier
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| BasisLength | 30 |
| SignalLength | 20 |
| SupertrendPeriod | 20 |
| SupertrendMultiplier | 4 |
| BbLength | 30 |
| BbWidth | 3 |
| CooldownBars | 10 |
| AtrLength | 14 |
| StopAtrMultiplier | 1.5 |

## Código-fonte

- [C#](CS/TwoMarsOkxStrategy.cs)
- [Python](PY/two_mars_okx_strategy.py)
