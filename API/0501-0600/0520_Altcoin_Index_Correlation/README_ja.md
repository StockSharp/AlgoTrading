# アルトコイン指数相関戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は、取引対象商品と参照指数のEMAトレンドを比較します。両方の高速EMAが低速EMAを上回ったときにロングを開き、両方が下回ったときにショートを開きます。オプションの逆ロジックにより、指数トレンドに逆らって取引したり、指数を完全にスキップしたりできます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
main := sign(main_fast_EMA-main_slow_EMA)
index := sign(index_fast_EMA-index_slow_EMA)*(IsInverseSignal ? -1 : 1)
IsIndexReferenceSkipped => index=main
L/S := main=index && main!=0
required := formed_inputs && (skip || main.OpenTime=index.OpenTime)
opposite_synchronized_signal => reverse_full_position
missing_or_stale_reference => no_signal
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

IndexSecurity を設定するか、IsIndexReferenceSkipped を明示的に有効にします。両銘柄の形成済み足の開始時刻が一致する必要があります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| FastEmaLength | 47 |
| SlowEmaLength | 50 |
| IndexFastEmaLength | 47 |
| IndexSlowEmaLength | 50 |
| CandleType | 5 min |
| IsIndexReferenceSkipped | false |
| IsInverseSignal | false |
| IndexSecurity | null |

## ソースコード

- [C#](CS/AltcoinIndexCorrelationStrategy.cs)
- [Python](PY/altcoin_index_correlation_strategy.py)
