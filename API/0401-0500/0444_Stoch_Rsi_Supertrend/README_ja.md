# Stochastic RSI SuperTrend戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

```text
rsi = RSI(C, RsiLength); raw = 100 * (rsi - min(rsi, StochLength)) / (max(rsi, StochLength) - min(rsi, StochLength)); flat_range => raw = 50
K = SMA(raw, KLength); D = SMA(K, DLength); ema = EMA(C, EmaLength); ST = SuperTrend(SupertrendLength, SupertrendMultiplier)
L: IsLongEnabled AND C > ema AND ST.up AND K < 20 AND K crosses above D
S: IsShortEnabled AND C < ema AND NOT ST.up AND K > 80 AND K crosses below D
X_L: K > 80 AND K crosses below D; X_S: K < 20 AND K crosses above D; exits take priority
```

指標が完全に形成された後、新しい確定足だけを評価します。SMA と母標準偏差には現在の終値を含め、EMA は SMA で初期化し、ATR/RSI は Wilder 平滑を使います。実際の建玉を +Volume、-Volume、ゼロへ調整し、重複時刻や未完了注文で再発注しません。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

シグナル注文後、CooldownBars の個数だけ後続の形成済み標本で新規建てを停止します。シグナル決済と標準の保護は待機中も有効です。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `CandleType` | `30 min` |
| `RsiLength` | `14` |
| `EmaLength` | `50` |
| `SupertrendLength` | `11` |
| `SupertrendMultiplier` | `2.0` |
| `CooldownBars` | `10` |
| `StochLength` | `14` |
| `KLength` | `3` |
| `DLength` | `3` |
| `IsLongEnabled` | `true` |
| `IsShortEnabled` | `false` |

## データと約定

[C#](CS/StochRsiSupertrendStrategy.cs) · [Python](PY/stoch_rsi_supertrend_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
