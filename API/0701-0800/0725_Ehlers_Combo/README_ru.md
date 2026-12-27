# Ehlers Combo — Стратегия

[English](README.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

Elegant Oscillator использует двухбаровую производную, нормированную RMS, обратное преобразование Фишера и двухполюсный SuperSmoother. Требуется согласование дециклера с вычитанием высокочастотной составляющей, рекурсивного instantaneous trend/trigger и отношения сигнал/шум. Противоположный trigger закрывает позицию после ExitLength баров удержания.

### Правила и формулы

Формулы явно определяют отсутствовавшие в исходном описании детали: подтверждение экстремумов, состав фильтров, объём и приоритет выхода.

```text
d = C-C[2]; rms = sqrt(mean(d^2,RmsLength)); fish = rms==0 ? 0 : tanh(d/rms)
angle = pi*sqrt(2)/Length; a=exp(-angle); c2=2*a*cos(angle); c3=-a^2
EO = (1-c2-c3)*(fish+priorFish)/2+c2*priorEO+c3*EO[2]
decycler = C-twoPoleHighPass(C,Length)
alpha = 2/(Length+1); trigger = 2*instantaneousTrend-trend[2]
SNR = variance(decycler,RmsLength)/mean(highPass^2,RmsLength)
long = EO>0 && C>decycler && trigger>trend && SNR>=SnrThreshold; short = mirrored
exit = barsHeld>=ExitLength && adverse trigger
B=(cos(.707*2*pi/Length)+sin(.707*2*pi/Length)-1)/cos(.707*2*pi/Length)
HP=(1-B/2)^2*(C-2*C[1]+C[2])+2*(1-B)*HP[1]-(1-B)^2*HP[2]
trend=(alpha-alpha^2/4)*C+alpha^2*C[1]/2-(alpha-3*alpha^2/4)*C[2]+2*(1-alpha)*trend[1]-(1-alpha)^2*trend[2]
initial trend[0..1]=C[0..1]; initial HP/EO/fish=0; zero RMS -> fish=0
zero noise: SNR=0 if signal variance is zero, otherwise unbounded
```

C# и Python используют приведённые правила на завершённых свечах. `C/O/H/L/V` — закрытие/открытие/максимум/минимум/объём; `A` — фактическая средняя цена исполнения входа. Для пересечений нужно предыдущее принятое наблюдение. Сигнальная заявка доводит фактическую позицию до полного целевого объёма. Защита проверяется по завершённому закрытию и отправляет рыночную заявку; исполнение ровно на уровне не гарантируется. Выход приоритетен. Даты и часы сессии заданы в UTC, сессия определяется по OpenTime свечи. Проценты задаются в процентных единицах (`1 = 1%`).

SMA, WMA и EMA используют завершённые наблюдения; начальное значение EMA — SMA. SD — стандартное отклонение с делителем N, регрессии используют номера наблюдений. Старший интервал собирается только из полного набора базовых свечей; последнее завершённое значение доступно до следующего полного интервала. Сигнал экстремума доступен после завершения всех правых подтверждающих свечей.

### Параметры и значения по умолчанию

| Параметр | По умолчанию |
|---|---|
| `CandleType` | `1 min` |
| `Length` | `20` |
| `RmsLength` | `10` |
| `SnrThreshold` | `1` |
| `ExitLength` | `5` |

Источники формул: [Elegant Oscillator](https://traders.com/Documentation/FEEDbk_docs/2022/02/TradersTips.html), [Decyclers](https://traders.com/Documentation/FEEDbk_docs/2015/09/TradersTips.html).
