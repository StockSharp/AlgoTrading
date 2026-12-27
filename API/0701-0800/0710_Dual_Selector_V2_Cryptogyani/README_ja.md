# Dual Selector V2 Cryptogyani — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

モード1はSMA交差と固定・追従利確。モード2は完成上位足SMA、一度の部分利確、残量のATRストップです。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
entry = crossUp(SMA(C,FastLength),SMA(C,SlowLength))
selector1Exit = fixed A*(1+TakeProfitPercent/100)
    OR activated bestClose*(1-TrailingProfitPercent/100)
selector2Entry = entry && C>completedHTFSMA
selector2Exit = one partial profit at A*(1+TakeProfitPercent/100), then ATR stop
partialRemaining = floor(position*(1-PartialProfitPercent/100)/VolumeStep)*VolumeStep
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 min` |
| `StrategySelector` | `1` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `HtfCandleType` | `1 h` |
| `HtfMaLength` | `20` |
| `IsTrailingProfitEnabled` | `false` |
| `TakeProfitPercent` | `2` |
| `TrailingProfitPercent` | `1` |
| `PartialProfitPercent` | `50` |
| `AtrPeriod` | `14` |
| `StopAtrMultiplier` | `2` |
