# Chandelier Exitと200 EMAフィルターを用いた戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略はATRベースのChandelier Exitレベルを使用して市場の方向性を判断します。価格が方向レベルを突破し、200期間EMAのトレンドフィルターと一致する場合にのみ取引を行います。

## 計算と執行の規則

窓は現在の確定足を含みます。標準偏差は母標準偏差で、記載の ATR と RSI は Wilder 平滑化を使います。交差は両系列の前値と現在値で比較します。

```text
ATR = Wilder_ATR(AtrPeriod)
long_raw = highest(close if IsCloseExtremums else high, AtrPeriod) - AtrMultiplier * ATR
short_raw = lowest(close if IsCloseExtremums else low, AtrPeriod) + AtrMultiplier * ATR
long_stop = max(long_raw, previous_long_stop) if previous_close > previous_long_stop else long_raw
short_stop = min(short_raw, previous_short_stop) if previous_close < previous_short_stop else short_raw
close > previous_short_stop -> direction = +1
else close < previous_long_stop -> direction = -1
direction_flip -> target = +Volume if direction > 0 && close > EMA(close, EmaLength)
    else -Volume if direction < 0 && close < EMA(close, EmaLength) else 0
```

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `AtrPeriod` | `22` |
| `AtrMultiplier` | `3` |
| `IsCloseExtremums` | `true` |
| `EmaLength` | `200` |
| `CandleType` | `00:01:00` |
