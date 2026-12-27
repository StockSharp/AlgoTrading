# SuperTrend + EMAリバウンド戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

```text
ema = EMA(C, EmaLength); ST = SuperTrend(AtrPeriod, AtrFactor)
L: IsLongEnabled AND (ST flips up OR (ST.up AND C[t-1] < ema[t-1] AND C > ema))
S: IsShortEnabled AND (ST flips down OR (NOT ST.up AND C[t-1] > ema[t-1] AND C < ema))
X_L: ST flips down; X_S: ST flips up; exits take priority
native take profit = TakeProfitPercent%; zero disables it; no separate stop loss
```

指標が完全に形成された後、新しい確定足だけを評価します。SMA と母標準偏差には現在の終値を含め、EMA は SMA で初期化し、ATR/RSI は Wilder 平滑を使います。実際の建玉を +Volume、-Volume、ゼロへ調整し、重複時刻や未完了注文で再発注しません。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

有効な標準百分率保護は実際の平均約定値を基準に買気配・売気配を監視し、約定済み建玉を成行で全決済します。発動値と約定値は異なる場合があります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `CandleType` | `30 min` |
| `AtrPeriod` | `10` |
| `AtrFactor` | `3.0` |
| `EmaLength` | `20` |
| `CooldownBars` | `10` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |
| `TakeProfitPercent` | `0` |

## データと約定

[C#](CS/SupertrendEmaReboundStrategy.cs) · [Python](PY/supertrend_ema_rebound_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
