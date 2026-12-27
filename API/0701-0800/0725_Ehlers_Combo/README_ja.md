# Ehlers Combo — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

RMS正規化微分、逆Fisher、SuperSmootherのElegantにdecycler・瞬時トレンド・信号雑音比を組み合わせます。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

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

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 min` |
| `Length` | `20` |
| `RmsLength` | `10` |
| `SnrThreshold` | `1` |
| `ExitLength` | `5` |

数式出典: [Elegant Oscillator](https://traders.com/Documentation/FEEDbk_docs/2022/02/TradersTips.html), [Decyclers](https://traders.com/Documentation/FEEDbk_docs/2015/09/TradersTips.html).
