# EMA 10 55 200 Long Only MTF — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

EMA10/55/200/500交差に完成日足・週足の確認を要求するロング限定。逆交差または5%損切りで決済します。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
long = flat && dailyEMA55>dailyEMA200 && weeklyEMA55>weeklyEMA200
    && ((crossUp(EMA10,EMA55) && H>EMA55) || crossUp(EMA55,EMA200) || crossUp(EMA10,EMA500))
exit = crossDown(EMA10,EMA200) || crossDown(EMA10,EMA500) || C<=A*(1-StopLossPercent/100)
higher frames: completed observations only
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

公開既定値を保持。内蔵2024年1か月では2025年限定日程や12×30日・200週の準備期間を満たせません。専用テストで制約を確認し、短縮足・日付移動の機構用設定を明示します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `4 h` |
| `EmaLength1` | `10` |
| `EmaLength2` | `55` |
| `EmaLength3` | `200` |
| `EmaLength4` | `500` |
| `DailyCandleType` | `1 d` |
| `WeeklyCandleType` | `7 d` |
| `StopLossPercent` | `5` |
