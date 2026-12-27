# Ema Cross Macd Session Start — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

MACD確認付きEMA交差。UTC初足は既存方向でも入り、逆交差・時間外で決済。夜間セッションにも対応します。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
MACDHistogram = EMA(C,MacdFastPeriod)-EMA(C,MacdSlowPeriod)-EMA(MACD,MacdSignalPeriod)
long = UTC session && (fast/slow EMA up-cross || first session candle already bullish) && histogram>0
short = mirrored; exit = adverse fast/slow EMA cross || outside session
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `5 min` |
| `FastEmaLength` | `9` |
| `SlowEmaLength` | `21` |
| `MacdFastPeriod` | `12` |
| `MacdSlowPeriod` | `26` |
| `MacdSignalPeriod` | `9` |
| `SessionStartHour` | `9` |
| `SessionEndHour` | `18` |
