# 日次パフォーマンス分析戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

SuperTrendの方向転換を取引しながら、曜日別および月の日付別のパフォーマンスを追跡します。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

```text
A = WilderATR(AtrLength); basicU/L = (High+Low)/2 +/- AtrMultiplier*A
U = basicU if basicU < previousU or previousClose > previousU, else previousU
L = basicL if basicL > previousL or previousClose < previousL, else previousL
initial formed direction = bullish; initial formation alone does not trade
bearish -> bullish when Close > U: target +Volume
bullish -> bearish when Close < L: target -Volume
TradingView direction -1 means bullish, +1 bearish (downward sign change buys)
realizedGross = closedQuantity*(actualExitFill-weightedActualEntryFill)*positionSign
group gross price profit by UTC closing-fill weekday and day of month
fees, financing and contract multiplier are excluded; reset clears report totals
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `AtrLength` | `10` |
| `AtrMultiplier` | `3` |
