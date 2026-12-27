# Ichimoku Cloud Width Breakout

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

一目均衡表の雲が通常より厚くなったとき、終値が雲の上なら買い、下なら売りで入ります。雲の中では新規注文を出しません。

## 売買ルール

C、O、H、L、V は確定足の終値、始値、高値、安値、出来高です。L / S は買い / 売りの新規建て、X_L / X_S は対応する建玉の全決済です。E は実際の平均約定建値です。

新しい確定足のみを処理します。指標と統計窓全体の形成を待ち、標準偏差がゼロの場合は新規建てしません。統計には現在の標本を含め、母標準偏差を使います。

```text
n = AvgPeriod
k = Multiplier
A,B = Ichimoku(TenkanPeriod, KijunPeriod, SenkouSpanBPeriod)
x = |A - B|
μ[t] = Σ(x[t−j], j=0..n−1) / n
σ[t] = √(Σ((x[t−j]−μ[t])², j=0..n−1) / n)
B− = μ - k × σ
B+ = μ + k × σ

L: x > B+ ∧ C > max(A,B)
S: x > B+ ∧ C < min(A,B)
X_L: x ≤ μ
X_S: x ≤ μ
```

n と k は以下の窓幅と倍率のパラメーターです。

A と B は StockSharp 一目均衡表指標のシフト済み先行スパン値です。価格が雲の内部にある場合は新規建てしません。

建玉がなく、売買が許可された場合だけ新規建てします。成行注文は実際の約定済み建玉を +Volume、-Volume、ゼロへ調整します。未完了の注文がある間は再発注しません。

損切り幅は `StopLoss`%、利確幅は 2% です。実際の約定価格を基準にローカルで売買気配を監視し、全数量を成行で決済します。約定価格は発動価格と異なる場合があります。

## 既定のパラメーター

```text
TenkanPeriod = 9
KijunPeriod = 26
SenkouSpanBPeriod = 52
AvgPeriod = 20
Multiplier = 2
CandleType = 5 min
StopLoss = 2.0
```

## ソースコード

[C#](CS/IchimokuWidthBreakoutStrategy.cs) | [Python](PY/ichimoku_width_breakout_strategy.py)
