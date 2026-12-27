# Buy Only EMA BB Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

買い専用です。中心は `EMA(close, EmaLength)`、距離は現在足を含む `BandDeviation × 母標準偏差(close, EmaLength)` です。建玉ゼロかつ非ブロック時、終値が EMA 超で偏差がゼロでなければ `Volume` を買います。シグナルの下限を初期ストップに固定し、利確水準を実際の平均入場価格に `RewardRiskRatio × max(0, 実際の入場価格 − 初期ストップ)` を加えて設定します。

後続の確定足は先に low を旧ストップ、次に high を固定利確と比較し、両方ならストップ優先です。終値が上限超なら退出チェック後に EMA 追従を有効化し、ストップは上昇だけ許します。利確後は後続の終値が EMA を厳密に下回るまで再入場を阻止し、損切りは阻止しません。退出は足確定後の全量成行で、足内保護注文ではありません。

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `EmaLength` | `40` |
| `BandDeviation` | `0.7` |
| `RewardRiskRatio` | `3` |
| `CandleType` | `00:01:00` |
