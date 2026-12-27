# ES ヒゲ長さデイトレード戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、ローソク足のヒゲの合計長さが移動平均にオフセットを加えた値を超えたときにロングポジションを建て、一定のバー数保有した後にポジションを決済します。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

```text
W = max(0,High-max(Open,Close)) + max(0,min(Open,Close)-Low)
window = PREVIOUS MaLength finished candles, excluding the signal candle
MaType=VolumeWeighted: average = sum(W*Volume)/sum(Volume)
MaType=Simple or all volumes zero: average = arithmetic mean(W)
flat and W > average + MaOffset*Security.PriceStep => buy Volume
close the actual remaining long after exactly HoldPeriods subsequent finished candles
no short or independent price stop
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `MaType` | `"VolumeWeighted"` |
| `MaOffset` | `10` |
| `HoldPeriods` | `18` |
