# Ehlers Combo — 策略

[English](README.md) | [Русский](README_ru.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md) | [日本語](README_ja.md)

RMS归一化两柱导数经逆Fisher及SuperSmoother生成Elegant振荡器；decycler、瞬时趋势与信噪比共同确认，持有足够柱数后逆向触发退出。

### 规则与公式

公式明确原描述未规定的枢轴确认、过滤组合、数量及退出优先级。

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

C#与Python按下列规则处理已完成K线。`C/O/H/L/V`为收盘/开盘/最高/最低/成交量，`A`为实际平均入场成交价。交叉需前一有效观察。订单将真实仓位调整到完整目标数量。保护在完成收盘时检查并发市场单，不保证在阈值成交；退出优先。日期和时段采用UTC，时段由OpenTime确定。百分比单位为`1 = 1%`。

均线只使用完成的观察，EMA由初始SMA播种。SD为总体标准差，回归横坐标为观察序号。高周期仅由完整基础周期桶组成，保留最近完成值。枢轴信号须等待全部右侧确认柱完成。

### 参数及默认值

| 参数 | 默认值 |
|---|---|
| `CandleType` | `1 min` |
| `Length` | `20` |
| `RmsLength` | `10` |
| `SnrThreshold` | `1` |
| `ExitLength` | `5` |

公式来源: [Elegant Oscillator](https://traders.com/Documentation/FEEDbk_docs/2022/02/TradersTips.html), [Decyclers](https://traders.com/Documentation/FEEDbk_docs/2015/09/TradersTips.html).
