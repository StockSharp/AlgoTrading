# 決算発表リバーサル戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

```text
R = 100 * (prior_daily_close / prior_daily_close[-LookbackDays] - 1)
date == EventDate: R >= ReversalThreshold => S; R <= -ReversalThreshold => L; R == 0 => no_entry
X_L, X_S: date >= EventDate + HoldingDays
```

EarningsCalendarFile は必須です。PublishedAt は UTC .NET O、EventDate は yyyy-MM-dd、BuybackActive は 0 または 1 です。各イベントについて実際の足確定時刻までに公開された最新更新だけを使います。日数は月〜金で数え、既知イベントごとに Volume で一度建て、予定日に実際の全建玉を決済します。架空の決算周期や価格による自社株買い代替は使いません。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `LookbackDays` | `5` |
| `HoldingDays` | `3` |
| `ReversalThreshold` | `1.2` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — 必須パス |

## データと約定

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementReversalStrategy.cs) · [Python](PY/earnings_announcement_reversal_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
