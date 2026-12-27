# Estratégia Arpit Bollinger Band

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Estratégia de rompimento de Bollinger Band que aguarda um fechamento fora das bandas há duas velas atrás e entra quando o preço rompe o extremo daquela barra.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
BB := EMA(C,BollingerLength) +/- population_std*BollingerMultiplier
L := position=0 && C[-2]<BB.lower[-2] && H>H[-2]
S := position=0 && C[-2]>BB.upper[-2] && L<L[-2]
buffer := entry_candle_range*StopBufferPercent/100
long_stop := entry_low-buffer; short_stop := entry_high+buffer
take := E +/- abs(E-stop)*RewardRatio
stop_or_take => target=0
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 1 min |
| BollingerLength | 20 |
| BollingerMultiplier | 1.5 |
| CooldownBars | 350 |
| StopBufferPercent | 5 |
| RewardRatio | 2 |

## Código-fonte

- [C#](CS/ArpitBollingerBandStrategy.cs)
- [Python](PY/arpit_bollinger_band_strategy.py)
