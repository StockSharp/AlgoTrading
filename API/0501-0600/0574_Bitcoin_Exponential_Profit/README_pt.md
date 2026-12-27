# Estratégia de Lucro Exponencial de Bitcoin

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia entra comprada quando a EMA rápida cruza acima da EMA lenta. O tamanho da posição é calculado a partir de um percentual de risco do patrimônio da conta. As saídas ocorrem em um cruzamento de EMA para baixo, stop-loss, take-profit ou trailing stop.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := cross_up(EMA(FastLength),EMA(SlowLength)); S := false
equity := starting_equity+PnL
risk_budget := equity*RiskPercent/100
risk_per_unit := signal_C*RiskPercent/100
quantity := floor_step(min(risk_budget/risk_per_unit,MaxVolume))
X_L := EMA_cross_down || C<=E*(1-RiskPercent/100) || C>=E*(1+RiskPercent*RewardMultiplier/100) || C<=peak_close*(1-TrailingPercent/100)
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| FastLength | 9 |
| SlowLength | 21 |
| CandleType | 1 min |
| RiskPercent | 1 |
| RewardMultiplier | 2 |
| TrailingPercent | 0.5 |

## Código-fonte

- [C#](CS/BitcoinExponentialProfitStrategy.cs)
- [Python](PY/bitcoin_exponential_profit_strategy.py)
