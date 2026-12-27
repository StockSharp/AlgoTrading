# Estratégia Três Vermelhas / Três Verdes com Filtro ATR

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Entra comprado após três velas de baixa consecutivas se o ATR estiver acima de sua SMA de 30 períodos. Sai após três velas de alta ou quando a duração máxima da operação é atingida.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
L := consecutive_red_candles>=3 && (AtrPeriod=0 || ATR(AtrPeriod)>SMA(ATR,30))
S := false
X_L := observed_holding_bars>=MaxTradeDuration || (IsGreenExitEnabled && consecutive_green_candles>=3)
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CandleType | 30 min |
| MaxTradeDuration | 20 |
| AtrPeriod | 14 |
| CooldownBars | 12 |
| IsGreenExitEnabled | true |

## Código-fonte

- [C#](CS/ThreeRedGreenVolatilityStrategy.cs)
- [Python](PY/three_red_green_volatility_strategy.py)
