# デバッグコンソール戦略
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

メッセージ履歴を制限し、戦略のメッセージをログに出力する診断コンソールです。

表は C# と Python 共通の実行可能なパラメーター仕様です。公表済みの数値初期値は維持し、元の説明にない値は実装上の選択として明示します。以下の規則で曖昧な計算と執行時刻を定義します。

## 計算と執行の規則

新しい確定足だけが結果を更新します。未確定・重複・古い入力では状態を変更しません。C# と Python は同じ計算を実行し、取引注文を作成しません。

```text
WriteMessage(text) writes to the strategy log and appends to retained console history
retain only the latest MaxMessages messages; dropping old history does not suppress log output
Evaluate(finished candle) writes UTC timestamp, state and OHLC once
IsIntrabarEnabled=false: active candles are ignored
IsIntrabarEnabled=true: active candle updates are logged too
duplicate or older finished candles are ignored
MessageCount/GetMessage expose retained history; reset clears it; no orders
```

## パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 Minutes` |
| `MaxMessages` | `100` |
| `IsIntrabarEnabled` | `false` |

