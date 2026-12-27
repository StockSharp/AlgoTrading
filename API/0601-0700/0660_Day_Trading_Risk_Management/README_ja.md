# リスク管理付きデイトレード戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、RSIが買われ過ぎレベルを下回っている間に速いEMAが遅いEMAを上抜けた時にロングエントリーします。RSIが売られ過ぎレベルを上回っている間に速いEMAが遅いEMAを下抜けた時にショートエントリーします。リスク管理には固定のテイクプロフィットとストップロスのパーセンテージを使用します。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

ネイティブ保護は実際の約定を基準に価格更新時に評価します。入場フィルターは保護決済を抑制しません。任意の保護機能はゼロで無効になります。

```text
F = EMA(Close,FastEmaPeriod); S = EMA(Close,SlowEmaPeriod); R = WilderRSI(Close,RsiLength)
previousF <= previousS and F > S and R < RsiOverbought and Position <= 0 => target +Volume
previousF >= previousS and F < S and R > RsiOversold and Position >= 0 => target -Volume
no RSI confirmation => no entry
native TakeProfitPercent and StopLossPercent protect actual filled entries on price updates
protection is fixed percentage distance, without trailing
reversals order Volume + abs(actual opposing Position)
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `FastEmaPeriod` | `20` |
| `SlowEmaPeriod` | `50` |
| `RsiLength` | `14` |
| `RsiOverbought` | `70` |
| `RsiOversold` | `30` |
| `TakeProfitPercent` | `2` |
| `StopLossPercent` | `1` |
