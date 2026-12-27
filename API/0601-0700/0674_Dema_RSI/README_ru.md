# Стратегия Dema RSI
[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Стратегия торгует пересечения RSI двойной экспоненциальной скользящей средней и её сглаженного значения. Длинная позиция открывается при пересечении RSI выше сглаженной линии, короткая – при обратном пересечении. Позиции защищаются тейк‑профитом, трейлинг‑стопом и опциональным фильтром торговой сессии.

Таблица задаёт исполняемый контракт параметров C# и Python. Опубликованные численные defaults сохранены; значения, отсутствовавшие в исходном описании, выбраны явно для реализации. Ниже уточнены неоднозначные формулы и моменты исполнения.

## Правила расчёта и исполнения

Индикаторы обновляются только завершёнными свечами. Сигнальная заявка исполняет всю разницу между целевым объёмом и фактической позицией, дожидаясь завершения предыдущей заявки. Правила C# и Python совпадают.

Нативная защита проверяется на обновлениях цены относительно фактических исполнений. Фильтр входа не запрещает защитные выходы. Ноль отключает соответствующий необязательный вид защиты.

```text
EMA1 = EMA(Close,MaLength); only formed EMA1 values enter EMA2 = EMA(EMA1,MaLength)
DEMA = 2*EMA1-EMA2; only formed EMA2 values enter WilderRSI(DEMA,RsiLength)
only formed, nonempty RSI values enter S = SMA(RSI,RsiSmoothingLength)
previousRSI <= previousS and RSI > S and Position <= 0 => target +Volume
previousRSI >= previousS and RSI < S and Position >= 0 => target -Volume
UseSession=true gates entries by current UTC decision time in [SessionStart,SessionEnd)
overnight sessions wrap midnight; equal start/end means unrestricted
TakeProfitPoints/TrailStopPoints are minimum-price ticks; zero disables that protection leg
enabled native market protection uses actual fills and can exit outside the entry session
```

## Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `RsiLength` | `14` |
| `RsiSmoothingLength` | `5` |
| `TakeProfitPoints` | `0` |
| `TrailStopPoints` | `0` |
| `UseSession` | `false` |
| `SessionStart` | `TimeSpan.FromHours(9)` |
| `SessionEnd` | `TimeSpan.FromHours(17)` |
