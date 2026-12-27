# EMA Shift Parallel — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

シフトした高速EMAでロング・ショートを分離し、個別有効化、実約定基準の側別ストップ・起動追跡・任意逆決済を適用します。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
longLine = fastEMA*(1-LongShiftPercent/100)
shortLine = fastEMA*(1+ShortShiftPercent/100)
long = IsLongEnabled && crossUp(longLine,slowEMA)
short = IsShortEnabled && crossDown(shortLine,slowEMA)
stop = A*sideStopPercent/100
trailActive = favorable(bestClose-A)>=A*sideTrailingActivationPercent/100
trailDistance = A*sideTrailingOffsetPercent/100
exit = stop || activated trail || (IsCloseSignalEnabled && adverse side-line cross)
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 min` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `true` |
| `FastEmaLength` | `10` |
| `SlowEmaLength` | `30` |
| `LongShiftPercent` | `0.1` |
| `ShortShiftPercent` | `0.1` |
| `LongStopPercent` | `2` |
| `ShortStopPercent` | `2` |
| `LongTrailingActivationPercent` | `1` |
| `ShortTrailingActivationPercent` | `1` |
| `LongTrailingOffsetPercent` | `0.5` |
| `ShortTrailingOffsetPercent` | `0.5` |
| `IsCloseSignalEnabled` | `true` |
