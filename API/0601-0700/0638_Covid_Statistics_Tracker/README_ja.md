# Covid統計トラッカー戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

COVID-19確認感染者数の増加率に基づいてトレードする戦略です。
感染者数の増加が加速したときに売り、増加が鈍化したときに買います。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

外部観測値を明示的に入力してください。BTC/TON による動作検証は、それらの系列の経済的な意味や収益性を検証しません。欠損値や将来公表値を取引価格で代用しません。

```text
PublishCases(region, publishedUtc, cumulativeCases) supplies external observations
publications for each region must increase in time, with nondecreasing nonnegative cases
only Region observations with publishedUtc <= candle.OpenTime are visible
L = Lookback; require 2*L+1 visible observations
growth = (cases[-1]-cases[-1-L]) / (cases[-1-L]-cases[-1-2*L])
zero denominator or insufficient publications => no signal
growth < 1 => target +Volume; growth > 1 => target -Volume; growth == 1 => hold
market OHLC is execution data only; no automatic COVID download or price proxy
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `5 Minutes` |
| `Region` | `"US"` |
| `Lookback` | `2` |
