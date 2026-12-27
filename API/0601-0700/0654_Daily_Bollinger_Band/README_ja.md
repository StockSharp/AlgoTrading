# 日足 Bollinger Band 戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

トレンドフィルターとATRベースのポジションサイジングを使用して、日足のBollinger Bandブレイクアウトを取引する戦略。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

```text
M = SMA(Close,BollingerLength); U/L = M +/- BollingerMultiplier*populationSD(Close)
A = WilderATR(AtrLength)
flat: previousClose <= previousU and Close > U AND M,U,L all increase => long
flat: previousClose >= previousL and Close < L AND M,U,L all decrease => short
riskBudget = AccountCapital*RiskPercent/100
quantity = floor(min(riskBudget/(A*AtrRiskMultiplier), Security.MaxVolume)/VolumeStep)*VolumeStep
skip quantities below Security.MinVolume
held long: previousClose >= previousM and Close < M => full close
held short: previousClose <= previousM and Close > M => full close
ATR controls entry sizing; no independent ATR stop is submitted
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Days` |
| `BollingerLength` | `20` |
| `BollingerMultiplier` | `2` |
| `AtrLength` | `14` |
| `AccountCapital` | `100000` |
| `RiskPercent` | `1` |
| `AtrRiskMultiplier` | `2` |
