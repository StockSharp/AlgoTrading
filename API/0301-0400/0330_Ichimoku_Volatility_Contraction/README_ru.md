# Ichimoku Volatility Contraction

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

При сжатии ATR цена закрытия должна оказаться за облаком Ишимоку. Взаимное положение Тенкан и Киджун должно подтверждать направление входа.

## Торговые правила

C, O, H, L и V — закрытие, открытие, максимум, минимум и объём завершённой свечи. L_entry / S_entry обозначают вход в длинную / короткую позицию; X_L / X_S — полное закрытие соответствующей позиции. E — фактическая средняя цена входа.

Обрабатываются только новые завершённые свечи. Сначала должны сформироваться все необходимые индикаторы и полные окна вторичной статистики. SMA и SD включают текущий отсчёт; SD — стандартное отклонение генеральной совокупности. Повторные и старые свечи игнорируются.

```text
T,K,A,B=Ichimoku(TenkanPeriod,KijunPeriod,SenkouSpanBPeriod)
a=ATR(AtrPeriod); squeeze=a <= SMA(a,AtrPeriod)-DeviationFactor*SD(a,AtrPeriod)

L_entry: squeeze AND C > max(A,B) AND T > K
S_entry: squeeze AND C < min(A,B) AND T < K
X_L: C < min(A,B) OR C < K
X_S: C > max(A,B) OR C > K
```

A и B — смещённые значения Senkou штатного индикатора Ichimoku StockSharp. Цена между границами облака не разрешает вход.

Допустимый противоположный сигнал одной рыночной заявкой разворачивает всю фактически исполненную позицию до противоположной цели Volume. Иначе перечисленные сигналы выхода закрывают её полностью. Незавершённая заявка блокирует следующую; вход требует разрешения на торговлю.

Стоп-лосс — 1%, тейк-профит — 2%. Локальная защита отсчитывает уровни от фактической цены входа, следит за bid и ask и закрывает всю позицию по рынку. Цена исполнения может отличаться от уровня срабатывания.

## Параметры по умолчанию

| Параметр | Значение |
|---|---|
| `TenkanPeriod` | `9` |
| `KijunPeriod` | `26` |
| `SenkouSpanBPeriod` | `52` |
| `AtrPeriod` | `14` |
| `DeviationFactor` | `2.0m` |
| `CandleType` | `TimeSpan.FromMinutes(5).TimeFrame()` |

## Исходный код

[C#](CS/IchimokuVolatilityContractionStrategy.cs) | [Python](PY/ichimoku_volatility_contraction_strategy.py)
