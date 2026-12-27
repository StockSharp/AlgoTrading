# Estratégia ALMA Optimized

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia combina uma média móvel Arnaud Legoux com uma EMA de longo prazo, ADX, RSI e Bandas de Bollinger. Um filtro baseado em ATR garante volatilidade suficiente. As posições utilizam múltiplos de ATR para stop-loss e take-profit, com uma saída opcional baseada em tempo.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
volatility := ATR(AtrLength)/C>MinimumAtr
ALMA := Gaussian_weighted_average(oldest_to_newest,AlmaLength,offset=0.65,sigma=6)
L := volatility && C>EMA(EmaLength) && C>ALMA && RSI>30 && ADX>AdxLevel && C<BB.upper
S := volatility && cross_down(C,EMA(FastEmaLength))
long_stop/take := E-entry_ATR*StopAtrMultiplier / E+entry_ATR*TakeAtrMultiplier
short_stop/take := E+entry_ATR*StopAtrMultiplier / E-entry_ATR*TakeAtrMultiplier
ExitBars>0 && holding_bars>=ExitBars => target=0
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

Os pesos ALMA seguem os preços do mais antigo ao mais recente. MinimumAtr é ATR/preço: 0.005 significa 0.5%.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| AlmaLength | 9 |
| EmaLength | 72 |
| CooldownBars | 7 |
| CandleType | 5 min |
| FastEmaLength | 20 |
| AtrLength | 14 |
| AdxLength | 10 |
| RsiLength | 14 |
| BbLength | 20 |
| BbMultiplier | 3 |
| MinimumAtr | 0.005 |
| AdxLevel | 30 |
| StopAtrMultiplier | 5 |
| TakeAtrMultiplier | 4 |
| ExitBars | 0 |

## Código-fonte

- [C#](CS/AlmaOptimizedStrategy.cs)
- [Python](PY/alma_optimized_strategy.py)
