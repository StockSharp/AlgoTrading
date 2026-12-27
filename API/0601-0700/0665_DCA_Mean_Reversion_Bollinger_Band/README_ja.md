# DCA 平均回帰 Bollinger Band 戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

価格がBollinger Bandの下限バンドを下抜けたとき、または毎月1日目に固定ドル額を購入します。指定した日付にすべてのポジションを決済します。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

予算は同じ通貨建ての銘柄を前提とします。数量は銘柄の刻みに切り下げ、制限を確認します。市場約定によって実際の金額は変わります。短い履歴や到達不能な利益水準では初期設定の決済動作を証明できません。

```text
M = SMA(Close,BollingerPeriod); L = M-BollingerMultiplier*populationSD(Close)
dates: OpenDate.Date <= candle.OpenTime.Date < CloseDate.Date
Bollinger signal: previousClose >= previousL and Close < L
monthly signal: first eligible formed finished candle in each new UTC calendar month
StrategyMode=Bollinger/Monthly/Combined selects the signals; simultaneous signals make one order
each signal buys floor(min(InvestmentAmount/Close,MaxVolume)/VolumeStep)*VolumeStep
quantities below MinVolume are skipped; all purchases add to the actual long
at/after CloseDate, sell the full remaining long once
decimal arithmetic preserves exact volume-step multiples in both languages
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `5 Minutes` |
| `InvestmentAmount` | `200` |
| `OpenDate` | `DateTime.MinValue` |
| `CloseDate` | `DateTime.MaxValue` |
| `StrategyMode` | `"Combined"` |
| `BollingerPeriod` | `20` |
| `BollingerMultiplier` | `2` |
