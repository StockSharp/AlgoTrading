# 相関配列戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は最大6つの銘柄のローリング相関行列を計算します。設定可能なしきい値を使用して相関レベルを記録し、資産間の関係を評価するのに役立てます。この戦略は分析専用であり、取引は実行されません。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

新しい確定足だけが結果を更新します。未確定・重複・古い入力では状態を変更しません。C# と Python は同じ計算を実行し、取引注文を作成しません。

```text
at most 6 distinct securities; default empty selection = strategy.Security
accept only new finished candles for each security
a matrix row requires all selected securities at exactly the same UTC open time
window = last LookbackPeriod complete rows of raw closes (no forward fill)
rho(X,Y) = sum((X-mean(X))*(Y-mean(Y))) / sqrt(sum((X-mean(X))^2)*sum((Y-mean(Y))^2))
constant column or insufficient rows => undefined (null)
levels: rho >= PositiveStrong/Medium/Weak => +3/+2/+1
        rho <= NegativeStrong/Medium/Weak => -3/-2/-1; otherwise 0
publish correlation, signed strength and SnapshotTime; no orders
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `5 Minutes` |
| `LookbackPeriod` | `100` |
| `PositiveWeak` | `0.3` |
| `PositiveMedium` | `0.5` |
| `PositiveStrong` | `0.7` |
| `NegativeWeak` | `-0.3` |
| `NegativeMedium` | `-0.5` |
| `NegativeStrong` | `-0.7` |
| `Securities` | `[]` |
