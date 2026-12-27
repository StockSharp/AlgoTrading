# Keltner Kalman Filter

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует по приведённым ниже правилам завершённых свечей в C# и Python.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
p = EMA(C,EmaPeriod); a=ATR(AtrPeriod)
x = scalar Kalman(C,KalmanProcessNoise,KalmanMeasurementNoise)
slope = OLS(x[t-9..t])

L_entry: C > p+AtrMultiplier*a AND slope > 0
S_entry: C < p-AtrMultiplier*a AND slope < 0
X_L: C <= p OR slope <= 0
X_S: C >= p OR slope >= 0
```

```text
x[0]=C[0]; P[0]=1
Ppred=P+Q; gain=Ppred/(Ppred+R)
x=x+gain*(C-x); P=(1-gain)*Ppred
```

Новый вход разрешён из нулевой позиции. При открытой позиции приоритет имеют сигналы выхода. Одна рыночная заявка доводит фактически исполненную позицию до +Volume, -Volume или нуля; незавершённая заявка блокирует следующую.

Локальная штатная защита использует фактическую цену исполнения, контролирует bid/ask и закрывает всю позицию по рынку. Указанные ниже расстояния SL и TP заданы в процентах; отсутствующий TP означает отсутствие тейк-профита.

```text
SL = 2 %
TP = 2 %
```

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `EmaPeriod` | `20` |
| `AtrPeriod` | `14` |
| `AtrMultiplier` | `2.0m` |
| `KalmanProcessNoise` | `0.01m` |
| `KalmanMeasurementNoise` | `0.1m` |
| `CandleType` | `TimeSpan.FromMinutes(15).TimeFrame()` |

## Исходный код

[C#](CS/KeltnerKalmanStrategy.cs) | [Python](PY/keltner_kalman_strategy.py)
