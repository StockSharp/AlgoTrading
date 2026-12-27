# BB ブレイクアウト・モメンタム・スクイーズ戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

BB Breakout Momentum Squeeze戦略は、Bollinger Bandsのブレイクアウトオシレーターとボラティリティスクイーズフィルターを組み合わせます。Bollinger BandsがKeltner Channelsの外に出たときにスクイーズが検出され、潜在的な拡大を示します。この拡大中に強気ブレイクアウトオシレーターが閾値を上回るとロングトレードが発生し、弱気クロスはショートトレードを使用します。ストップはATRバンドに基づき、リスク-リワード目標がエグジットロジックを完成させます。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
bull := 100*SMA(max(C-BB.upper,0))/SMA(abs(C-BB.upper))
bear := 100*SMA(max(BB.lower-C,0))/SMA(abs(BB.lower-C))
squeeze_off := squeeze_BB.upper>KC.upper || squeeze_BB.lower<KC.lower
KC := EMA(C,SqueezeLength) +/- ATR(SqueezeLength)*KcMultiplier
L/S := position=0 && squeeze_off && cross_up(bull/bear,Threshold)
long_stop := SMA(C-ATR*AtrMultiplier,3)[entry]
short_stop := SMA(C+ATR*AtrMultiplier,3)[entry]
take := E +/- abs(E-stop)*RrRatio
stop_or_take => target=0
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| CandleType | 5 min |
| BbLength | 14 |
| BbMultiplier | 1.0 |
| Threshold | 50 |
| SqueezeLength | 20 |
| SqueezeBbMultiplier | 2.0 |
| KcMultiplier | 2.0 |
| AtrLength | 30 |
| AtrMultiplier | 1.4 |
| RrRatio | 1.5 |

## ソースコード

- [C#](CS/BbBreakoutMomentumSqueezeStrategy.cs)
- [Python](PY/bb_breakout_momentum_squeeze_strategy.py)
