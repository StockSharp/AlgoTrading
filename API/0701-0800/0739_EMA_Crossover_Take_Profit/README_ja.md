# EMA Crossover Take Profit — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

EMA20/50交差と参考EMA200。信号足範囲から実約定基準の4目標を固定し、いずれかの到達か3%損切りで全決済します。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
entry = EMA20/EMA50 crossover; reference = EMA(C,ReferenceEmaLength)
range = signalHigh-signalLow; target_i = A+sign(position)*range*TargetMultiplier_i
exit = any target reached || adverse A*StopLossPercent/100
CandleDirection = sign(EMA20-EMA50)
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

確定足を高速EMA≥低速EMAなら緑、それ以外は赤に明示着色します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `20` |
| `SlowEmaLength` | `50` |
| `ReferenceEmaLength` | `200` |
| `TargetMultiplier1` | `1` |
| `TargetMultiplier2` | `2` |
| `TargetMultiplier3` | `3` |
| `TargetMultiplier4` | `4` |
| `StopLossPercent` | `3` |
