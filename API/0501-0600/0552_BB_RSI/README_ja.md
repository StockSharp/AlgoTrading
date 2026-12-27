# BB + RSI 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、価格がBollinger Bandsの下限バンドを下回って終値をつけ、RSIが買いレベルを下回っているときに買いエントリーします。RSIが出口レベルを上回るか、価格が高値から指定のトレーリングステップ比率だけ下落したときにポジションをクローズします。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := C<BB.lower && RSI<RsiBuyLevel
S := false
X_L := RSI>RsiExitLevel || C<=peak_close*(1-TrailingStep/100)
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 5 min |
| BbPeriod | 20 |
| BbDeviation | 1.5 |
| RsiPeriod | 13 |
| RsiBuyLevel | 48 |
| RsiExitLevel | 52 |
| TrailingStep | 2 |

## ソースコード

- [C#](CS/BbRsiStrategy.cs)
- [Python](PY/bb_rsi_strategy.py)
