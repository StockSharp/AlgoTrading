# Earnings Splits Dividends — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

市場ニュースを購読し決算・分割・配当の単語を抽出。個別切替、重複排除、記録を行い、注文は送信しません。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
categories = earnings/earning | split/splits | dividend/dividends
tokenization = lowercase ASCII letters, whole words
accept = enabled category && (market-wide || same Security)
identity = news.Id ?? (ServerTime,Security,Headline)
EvaluateNews -> bool; AnnouncementCount; LastHeadline; information log; no orders
```

C#とPythonは同じ計算結果を公開します。確定観測を公表時刻で同期します。このモジュールは報告用データを生成し、売買注文を送りません。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `IsEarningsEnabled` | `true` |
| `IsSplitsEnabled` | `true` |
| `IsDividendsEnabled` | `true` |

