# Estratégia de Cruzamento de MA com Consciência de Estado

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia seleciona diferentes pares de médias móveis com base na inclinação e na posição relativa de uma EMA base. Uma posição comprada é aberta quando a MA rápida escolhida cruza acima da MA lenta correspondente, e fechada quando cruza de volta abaixo.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
rising := base_EMA[t]>base_EMA[t-SlopeLookback]
above := C>=base_EMA[t]
pair := (rising,above) selects {trend,retrace,counter,bear}_EMA_pair
L := cross_up(selected_fast,selected_slow)
S := false
X_L := cross_down(selected_fast,selected_slow)
previous_and_current_values := same_selected_pair
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

SlopeLookback separa a inclinação da EMA base da posição do preço; a inclinação de uma barra não permite os quatro regimes.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 1 min |
| FastLength | 15 |
| SlowLength | 45 |
| CooldownBars | 350 |
| BaseLength | 100 |
| RetraceFastLength | 10 |
| RetraceSlowLength | 30 |
| CounterFastLength | 20 |
| CounterSlowLength | 60 |
| BearFastLength | 30 |
| BearSlowLength | 90 |
| SlopeLookback | 5 |

## Código-fonte

- [C#](CS/StateAwareMaCrossStrategy.cs)
- [Python](PY/state_aware_ma_cross_strategy.py)
