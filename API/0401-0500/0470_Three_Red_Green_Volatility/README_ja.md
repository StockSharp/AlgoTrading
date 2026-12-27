# ATR フィルター付き三陰線 / 三陽線戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

ATR が 30 期間 SMA を上回っている場合に、3 本連続する弱気ローソク足の後にロングを建てます。3 本の陽線が出るか、最大トレード期間に達した際に決済します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := consecutive_red_candles>=3 && (AtrPeriod=0 || ATR(AtrPeriod)>SMA(ATR,30))
S := false
X_L := observed_holding_bars>=MaxTradeDuration || (IsGreenExitEnabled && consecutive_green_candles>=3)
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 30 min |
| MaxTradeDuration | 20 |
| AtrPeriod | 14 |
| CooldownBars | 12 |
| IsGreenExitEnabled | true |

## ソースコード

- [C#](CS/ThreeRedGreenVolatilityStrategy.cs)
- [Python](PY/three_red_green_volatility_strategy.py)
