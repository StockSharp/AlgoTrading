# ADX・回帰モメンタム戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

```text
m = linear_regression_slope(C, MomentumLength); a = ADX(AdxLength)
m_peak: m[t-1] > m[t-2] AND m[t-1] > m; a_peak: a[t-1] > a[t-2] AND a[t-1] > a
L: a > AdxKeyLevel AND ((m_peak AND a < a[t-1]) OR (a_peak AND m[t-1] < 0 AND m > m[t-1]))
X_L: a < AdxKeyLevel OR (IsMomentumExitEnabled AND m_peak); exits take priority; S = disabled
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
| `AdxLength` | `14` |
| `AdxKeyLevel` | `20` |
| `CooldownBars` | `10` |
| `MomentumLength` | `20` |
| `IsMomentumExitEnabled` | `true` |

## データと約定

[C#](CS/AdxTesterStrategy.cs) · [Python](PY/adx_tester_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
