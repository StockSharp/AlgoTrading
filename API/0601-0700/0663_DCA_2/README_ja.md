# DCA戦略 2
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、指定した年範囲内で赤いHeikin Ashiローソクに続いて緑のローソクが出現したときに購入します。RSIが閾値を下回るか、終了日に達したときにポジションを部分的に決済します。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

```text
HAclose = (Open+High+Low+Close)/4
first HAopen = (Open+Close)/2; next HAopen = (previousHAopen+previousHAclose)/2
after WilderRSI(Close,RsiLength) forms, red HA -> green HA adds Volume
StartYear <= current UTC decision year <= EndYear gates entries
held long and previousRSI >= ExitRsi and RSI < ExitRsi => reduce by ExitPercent
reduction = floor(actualPosition*ExitPercent/100/VolumeStep)*VolumeStep
at first decision year > EndYear reduce once by ExitPercent, then stop all activity
ExitPercent < 100 can intentionally leave a residual long after the end year
skip reductions below minimum volume; never short
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `StartYear` | `2021` |
| `EndYear` | `9999` |
| `ExitPercent` | `50` |
| `ExitRsi` | `70` |
| `RsiLength` | `14` |
