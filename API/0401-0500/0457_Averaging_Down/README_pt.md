# Estratégia de Promediação para Baixo

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia abre uma posição quando o preço se move para fora de uma banda baseada em ATR ao redor do EMA. Se o mercado se mover contra a posição, a estratégia adiciona a ela usando desvios percentuais escalonados (DCA). O lucro é realizado quando o preço retorna à entrada média mais uma porcentagem fixa.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := C > EMA(EmaLength) + ATR(AtrLength)*AtrMultiplier
S := C < EMA(EmaLength) - ATR(AtrLength)*AtrMultiplier
X_L := C >= E*(1+TpPercent/100)
X_S := C <= E*(1-TpPercent/100)
DCA_distance[k] := BaseDeviationPercent*StepScale^k/100
DCA_quantity[k] := floor_step(Volume*DcaSizeMultiplier^(k+1))
0 <= k < MaxDcaLevels; anchor := last_actual_fill
initial_quantity := Volume; cooldown_scope := new_cycles
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| EmaLength | 50 |
| AtrLength | 14 |
| AtrMultiplier | 2 |
| TpPercent | 2 |
| CooldownBars | 10 |
| BaseDeviationPercent | 1 |
| StepScale | 1.5 |
| DcaSizeMultiplier | 2 |
| MaxDcaLevels | 3 |

## Código-fonte

- [C#](CS/AveragingDownStrategy.cs)
- [Python](PY/averaging_down_strategy.py)
