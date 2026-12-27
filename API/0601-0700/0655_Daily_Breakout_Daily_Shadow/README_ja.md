# 日足ブレイクアウト・日足シャドウ戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

この戦略は直近2本の完成した日足ローソク足を使用して日足ブレイクアウトを取引します。新しい日の開始時に全ての未決済ポジションをクローズします。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

指標は確定足だけで更新します。シグナル注文は目標数量と実際の約定建玉との差全量を発注し、前の注文が終了するまで待ちます。C# と Python は同じ規則を実装します。

```text
CandleType must be one UTC day; only completed daily candles enter the calculation
on completion of day D (start of next UTC day), first liquidate any previous position
bodyHigh/Low = max/min(Open,Close) of day D-1
day D Open < bodyHigh and day D Close > bodyHigh => open +Volume
day D Open > bodyLow and day D Close < bodyLow => open -Volume
otherwise remain flat
a new entry waits for the full exit fill; even a same-side daily signal closes then reopens
the final position awaits the next daily boundary, not an artificial test-end close
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Days` |
