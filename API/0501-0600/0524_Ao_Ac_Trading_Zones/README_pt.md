# Estratégia de Zonas de Trading AO AC

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia reproduz o conceito "AO/AC Trading Zones". Combina o Awesome Oscillator (AO), Acceleration/Deceleration (AC) e os fractais de Bill Williams para construir uma pirâmide de posições compradas quando o momentum acelera acima da linha dos dentes do Alligator.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
AO := SMA((H+L)/2,AoFastLength)-SMA((H+L)/2,AoSlowLength)
AC := AO-SMA(AO,AcLength)
green := C>shifted_SMMA_teeth && C>EMA(EmaLength) && AO>AO[-1] && AC>AC[-1]
consecutive_green>=2 && layers<MaxPyramids => target=position+Volume
MaxPyramids<=5
confirmed_lower_fractal_high && confirmed_lower_fractal_low => target=0
fifth_consecutive_green => stop=max(previous_stop,current_low)
C<stop => target=0
fractal_confirmation := FractalLength left_bars + FractalLength right_bars
cooldown_scope := new_cycles
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| EmaLength | 50 |
| CooldownBars | 350 |
| CandleType | 1 min |
| TeethLength | 8 |
| TeethShift | 5 |
| AoFastLength | 5 |
| AoSlowLength | 34 |
| AcLength | 5 |
| FractalLength | 2 |
| MaxPyramids | 5 |

## Código-fonte

- [C#](CS/AoAcTradingZonesStrategy.cs)
- [Python](PY/ao_ac_trading_zones_strategy.py)
