# 自社株買いを伴う決算発表戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

## 売買ルール

```text
L: EventDate - DaysBefore <= date <= EventDate AND BuybackActive == 1
X_L: date >= EventDate + DaysAfter
```

EarningsCalendarFile は必須です。PublishedAt は UTC .NET O、EventDate は yyyy-MM-dd、BuybackActive は 0 または 1 です。各イベントについて実際の足確定時刻までに公開された最新更新だけを使います。日数は月〜金で数え、既知イベントごとに Volume で一度建て、予定日に実際の全建玉を決済します。架空の決算周期や価格による自社株買い代替は使いません。

`C_d[-n]` は C_d より n 個前の観測日次セッションの終値です。順位は過去の日付だけで計算し、`crosses above/below` は現在と前回の形成済み値を比較します。同値だけでは交差としません。

独立したストップや利食いは設定しません。記載の決済シグナルで成行の全決済を行います。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| `DaysBefore` | `5` |
| `DaysAfter` | `1` |
| `CandleType` | `5 min` |
| `EarningsCalendarFile` | `null` — 必須パス |

## データと約定

```csv
PublishedAt,SecurityId,EventDate,BuybackActive
```

[C#](CS/EarningsAnnouncementsWithBuybacksStrategy.cs) · [Python](PY/earnings_announcements_with_buybacks_strategy.py)

実行可能な売買ルールであり、収益を保証しません。カレンダーテストは保存済み BTC/TON の足を丸ごと指定日へ移して仕組みを検証し、株式・ファンド・通貨・商品・決算イベントの過去の収益を示しません。
