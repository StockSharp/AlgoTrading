# DCA Simulation CryptoCommunity戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、オプションのセーフティオーダーとトレーリングテイクプロフィットを備えたドルコスト平均法をシミュレートします。ベースオーダーから始まり、定期的に追加資本を投資したり、価格下落後に平均コストを下げることができます。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

予算は同じ通貨建ての銘柄を前提とします。数量は銘柄の刻みに切り下げ、制限を確認します。市場約定によって実際の金額は変わります。短い履歴や到達不能な利益水準では初期設定の決済動作を証明できません。

```text
eligible dates: StartDate.Date <= candle.OpenTime.Date < EndDate.Date
flat and eligible => buy BaseAmount in quote currency
average entry uses actual fills, not signal closes
held long: safetyPeak = max(safetyPeak,Close)
if IsSafetyEnabled and Close <= safetyPeak*(1-SafetyDeviationPercent/100):
    buy SafetyAmount; reset safetyPeak to this Close
else if IsDcaEnabled and elapsed finished bars since base entry % DcaEveryCandles == 0:
    buy DcaAmount
Close >= averageFilledEntry*(1+TakeProfitPercent/100) arms profit exit
armed and trailing disabled => full market close
armed and trailing enabled => track qualifying peak; Close <= peak*(1-TrailPercent/100) closes
profit exit has priority over additions; safety has priority over a simultaneous periodic buy
at/after EndDate, liquidate the actual long and stop buying
quantity = floored quote budget / signal Close within instrument bounds
exits use finished closes, not intrabar high/low; a market fill may differ
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `BaseAmount` | `100` |
| `DcaAmount` | `10` |
| `DcaEveryCandles` | `30` |
| `IsDcaEnabled` | `true` |
| `SafetyAmount` | `100` |
| `SafetyDeviationPercent` | `15` |
| `IsSafetyEnabled` | `true` |
| `TakeProfitPercent` | `1000` |
| `TrailPercent` | `25` |
| `IsTrailingEnabled` | `true` |
| `StartDate` | `2021-11-01T00:00:00Z` |
| `EndDate` | `9999-01-01T00:00:00Z` |
