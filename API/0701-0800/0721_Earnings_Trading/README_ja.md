# Earnings Trading — 戦略

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [Português](README_pt.md)

明示UTC決算日程の各窓で一度入り、決済日以降の最初の足で優先決済。MaxValueは未設定です。

### 規則と数式

数式は元の説明で未確定だった確認方法、フィルター、数量、決済優先順位を定義します。

```text
entry_i = !previouslyEntered_i && EntryDate_i.Date<=OpenTime.Date<ExitDate_i.Date
exit_i = held slot i && OpenTime.Date>=ExitDate_i.Date
EntryDate_i.Date < ExitDate_i.Date; configured dates must be UTC
Direction = Long | Short; exit has priority; each configured slot enters at most once
```

C#とPythonは確定足を処理します。`C/O/H/L/V`は終値・始値・高値・安値・出来高、`A`は実際の平均約定価格です。交差には直前観測が必要で、注文は実建玉から目標全数量へ調整します。保護は確定終値で判定して成行注文を送り、閾値での約定は保証しません。決済優先。日付・時間帯はUTCとOpenTimeで判定し、割合は`1 = 1%`です。

### パラメーターと初期値

| パラメーター | 初期値 |
|---|---|
| `CandleType` | `1 d` |
| `EntryDate1` | `DateTime.MaxValue` |
| `ExitDate1` | `DateTime.MaxValue` |
| `EntryDate2` | `DateTime.MaxValue` |
| `ExitDate2` | `DateTime.MaxValue` |
| `Direction` | `Long` |
