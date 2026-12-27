# E9 Shark 32 Pattern — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

厳密な3本の内包足後に初足の範囲を突破したら売買。範囲の鏡像目標と実約定基準の側別損切りを使用します。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
H1>H2>H3 && L1<L2<L3
nextClose>H1 -> long, target=H1+(H1-L1)*TargetMultiplier
nextClose<L1 -> short, target=L1-(H1-L1)*TargetMultiplier
stopDistance = A*(long ? StopLossLong : StopLossShort)/100
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 min` |
| `StopLossLong` | `2` |
| `StopLossShort` | `2` |
| `TargetMultiplier` | `1` |
