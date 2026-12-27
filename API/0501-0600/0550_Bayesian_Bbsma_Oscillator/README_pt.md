# Estratégia de Oscilador Bayesian BBSMA

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia estima a probabilidade de a próxima vela romper para cima ou para baixo usando um modelo Bayesian construído a partir de Bollinger Bands e uma média móvel simples. A confirmação opcional dos indicadores Accelerator e Alligator de Bill Williams pode filtrar os sinais. Quando a probabilidade de uma ruptura ascendente ultrapassa o limiar, uma operação longa é aberta. Uma alta probabilidade de ruptura descendente aciona um curto.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
levels := {BB.upper,BB.middle,SMA}
p_i := count(C>level_i)/(count(C>level_i)+count(C<level_i)), over BayesPeriod
sigma_up := product(p_i)/(product(p_i)+product(1-p_i)); sigma_down := inverse_odds
prime := sigma_up*sigma_down/(sigma_up*sigma_down+(1-sigma_up)*(1-sigma_down))
threshold := LowerThreshold/100
L/S := cross_up(sigma_up/down,threshold) || (cross_up(prime,threshold) && matching_probability_dominates)
IsBwConfirmationEnabled => matching_AO_AC_direction && O,C beyond shifted_SMMA_jaw
opposite_signal => reverse_full_position
undefined_denominator => no_signal
stop_loss := none; take_profit := none
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 5 min |
| BbSmaPeriod | 20 |
| BbStdDevMult | 2.5 |
| AoFast | 5 |
| AoSlow | 34 |
| AcFast | 5 |
| SmaPeriod | 20 |
| BayesPeriod | 20 |
| LowerThreshold | 15 |
| JawLength | 13 |
| IsBwConfirmationEnabled | false |

## Código-fonte

- [C#](CS/BayesianBbsmaOscillatorStrategy.cs)
- [Python](PY/bayesian_bbsma_oscillator_strategy.py)
