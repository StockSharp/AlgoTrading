# データチャート戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

設定可能な期間にわたって価格変位サンプルを収集し、散布分析のためにATRまたはパーセントで正規化します。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

新しい確定足だけが結果を更新します。未確定・重複・古い入力では状態を変更しません。C# と Python は同じ計算を実行し、取引注文を作成しません。

```text
displacement = Close[i] - Close[i-DisplacementPeriod]
Normalization=Percent: sample = 100*(Close[i]/Close[i-DisplacementPeriod]-1)
Normalization=Absolute: sample = displacement/WilderATR(AtrLength)[i]
Absolute denotes ATR multiples, not a raw quote-currency displacement
skip unformed windows, zero price denominators and zero ATR
retain only MaxSamples latest normalized samples in chronological order
SampleCount/GetSample expose scatter-analysis inputs; no orders
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `DisplacementPeriod` | `20` |
| `AtrLength` | `14` |
| `MaxSamples` | `500` |
| `Normalization` | `UnitTypes.Percent` |
