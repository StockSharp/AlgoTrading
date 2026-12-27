# DEMA RSI戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は二重指数移動平均のRSIとその平滑化値のクロスオーバーを取引します。RSIが平滑化ラインを上抜けたときにロングポジションを建て、逆のクロスオーバーでショートポジションを建てます。ポジションはテイクプロフィット、トレーリングストップ、およびオプションの取引セッションフィルターで保護できます。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

ネイティブ保護は実際の約定を基準に価格更新時に評価します。入場フィルターは保護決済を抑制しません。任意の保護機能はゼロで無効になります。

```text
EMA1 = EMA(Close,MaLength); only formed EMA1 values enter EMA2 = EMA(EMA1,MaLength)
DEMA = 2*EMA1-EMA2; only formed EMA2 values enter WilderRSI(DEMA,RsiLength)
only formed, nonempty RSI values enter S = SMA(RSI,RsiSmoothingLength)
previousRSI <= previousS and RSI > S and Position <= 0 => target +Volume
previousRSI >= previousS and RSI < S and Position >= 0 => target -Volume
UseSession=true gates entries by current UTC decision time in [SessionStart,SessionEnd)
overnight sessions wrap midnight; equal start/end means unrestricted
TakeProfitPoints/TrailStopPoints are minimum-price ticks; zero disables that protection leg
enabled native market protection uses actual fills and can exit outside the entry session
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaLength` | `20` |
| `RsiLength` | `14` |
| `RsiSmoothingLength` | `5` |
| `TakeProfitPoints` | `0` |
| `TrailStopPoints` | `0` |
| `UseSession` | `false` |
| `SessionStart` | `TimeSpan.FromHours(9)` |
| `SessionEnd` | `TimeSpan.FromHours(17)` |
