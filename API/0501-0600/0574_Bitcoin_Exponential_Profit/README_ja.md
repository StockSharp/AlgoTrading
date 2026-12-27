# Bitcoin 指数的利益戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は高速EMAが低速EMAを上抜けるとロングに入ります。ポジションサイズは口座資産のリスクパーセンテージから計算されます。エグジットはEMAの下抜け、ストップロス、テイクプロフィット、またはトレーリングストップで発生します。

## 売買ルール

以下の式が新規建て、決済、建玉管理の規則を定義します。パラメーター名は両実装の公開設定に対応します。

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

```text
L := cross_up(EMA(FastLength),EMA(SlowLength)); S := false
equity := starting_equity+PnL
risk_budget := equity*RiskPercent/100
risk_per_unit := signal_C*RiskPercent/100
quantity := floor_step(min(risk_budget/risk_per_unit,MaxVolume))
X_L := EMA_cross_down || C<=E*(1-RiskPercent/100) || C>=E*(1+RiskPercent*RewardMultiplier/100) || C<=peak_close*(1-TrailingPercent/100)
```

## データと約定

シグナルは確定足と形成済み履歴を使用します。注文数量は実際の約定建玉から求め、全反転には既存建玉の決済を含めます。銘柄の数量制限と数量刻みを守ります。

## 既定のパラメーター

| パラメーター | 既定値 |
|---|---|
| FastLength | 9 |
| SlowLength | 21 |
| CandleType | 1 min |
| RiskPercent | 1 |
| RewardMultiplier | 2 |
| TrailingPercent | 0.5 |

## ソースコード

- [C#](CS/BitcoinExponentialProfitStrategy.cs)
- [Python](PY/bitcoin_exponential_profit_strategy.py)
