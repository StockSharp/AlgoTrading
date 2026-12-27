# Entry Fragger Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Conta os corpos consecutivos anteriores ao sinal. A regra de venda exige, conforme a estratégia, que a vela vermelha feche acima da nuvem superior. IsReverseEnabled=false encerra a posição contrária sem invertê-la; uma nova entrada posterior a partir de zero continua possível.

## Regras de negociação

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

Os sinais usam apenas novas velas concluídas, após a formação dos indicadores e do histórico necessário. Exigem permissão para negociar e conclusão da ordem anterior.

```text
F = EMA(C,EmaPeriod)
U = F + SD(C,DeviationPeriod)/4
N_red = consecutive(C < O)[t−1]
N_green = consecutive(C > O)[t−1]

L: N_red ≥ BuySignalAccuracy ∧ C[t−1] < F[t−1] ∧ C > O ∧ C > U
S: N_green ≥ SellSignalAccuracy ∧ C[t−1] > O[t−1] ∧ C < O ∧ C > U
X_L: S
X_S: L
```

O sinal oposto leva a posição real ao Volume completo contrário; inverter +Volume para -Volume exige 2 × Volume. Sinais no mesmo sentido não aumentam a exposição.

Não há stop ou alvo de lucro separado; os sinais de saída indicados encerram toda a posição a mercado.

## Parâmetros padrão

```text
BuySignalAccuracy = 2
SellSignalAccuracy = 2
EmaPeriod = 50
DeviationPeriod = 20
IsReverseEnabled = true
CandleType = 1 min
```

## Código-fonte

[C#](CS/EntryFraggerStrategy.cs) | [Python](PY/entry_fragger_strategy.py)
