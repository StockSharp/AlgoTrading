# Alpha RSI ブレイクアウト戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

SMAとRSIを使用して、価格がSMAを上回っている時にRSIが閾値を上抜けするクロスを捉えます。RSIがテイクプロフィットレベルに達した後、トレーリングストップが起動します。RSIストップロス、テイクプロフィット到達、またはトレーリングストップで決済します。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

RSI は Wilder 平滑化を使います。手動トレーリング決済は確定終値で判定し、足確定後に成行発注します。足中のストップとは発注時刻と約定価格が異なります。

```text
S = SMA(Close,SmaLength); R = WilderRSI(Close,RsiLength)
flat and previousR <= EntryRsi and R > EntryRsi and Close > S => target +Volume
highClose = max(actualEntryFill, subsequent finished closes)
R < StopRsi => target 0
R >= TakeProfitRsi: if trailing disabled, target 0; otherwise arm the trailing exit
armed trailing and Close <= highClose*(1-TrailPercent/100) => target 0
manual exits are evaluated after finished candles; no intrabar stop execution is claimed
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `SmaLength` | `200` |
| `RsiLength` | `14` |
| `EntryRsi` | `60` |
| `StopRsi` | `40` |
| `TakeProfitRsi` | `75` |
| `TrailPercent` | `1` |
| `IsTrailingEnabled` | `true` |
