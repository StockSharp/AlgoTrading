# Dynamic Volatility Differential Model — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

明示されたIVから年率換算実現変動を減算。直前5値の偏差±7.1倍超で入り、逆ゼロ交差で決済します。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
HV = 100*sqrt(AnnualizationPeriods)*SD(log(C/prior(C)),Length)
D = externalIVPercent-HV
bound = StdevMultiplier*SD(previous Length differentials)
long = flat && D>bound; short = flat && D<-bound
exitLong = crossDown(D,0); exitShort = crossUp(D,0)
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

平均は確定観測のみで計算し、EMA初期値はSMAです。SDは母標準偏差、回帰は観測番号を使います。上位足は完全な基準足集合から生成し、最後の完成値を保持します。ピボットは右側の確認足が全て確定してから利用します。

外部系列は指定の意味・単位を持つ別銘柄として明示設定します。欠測は結合シグナルを進めません。BTC/TONの機構テストは実VIX・EPU・占有率・決算履歴を提供しません。

105120は365日連続5分観測に相当。CandleType変更時は年換算観測数も変更します。VolatilitySymbolはラベル、VolatilitySecurityは必須入力。機構テストは分足と係数252、BTC/TON代理値を明示します。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `5 min` |
| `Length` | `5` |
| `StdevMultiplier` | `7.1` |
| `VolatilitySecurity` | `null` |
| `VolatilitySymbol` | `TVC:VIX` |
| `AnnualizationPeriods` | `105120` |
