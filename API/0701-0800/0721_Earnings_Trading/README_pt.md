# Earnings Trading — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Dois calendários UTC explícitos entram uma vez por janela e saem a partir da data indicada; MaxValue desativa a janela.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
entry_i = !previouslyEntered_i && EntryDate_i.Date<=OpenTime.Date<ExitDate_i.Date
exit_i = held slot i && OpenTime.Date>=ExitDate_i.Date
EntryDate_i.Date < ExitDate_i.Date; configured dates must be UTC
Direction = Long | Short; exit has priority; each configured slot enters at most once
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 d` |
| `EntryDate1` | `DateTime.MaxValue` |
| `ExitDate1` | `DateTime.MaxValue` |
| `EntryDate2` | `DateTime.MaxValue` |
| `ExitDate2` | `DateTime.MaxValue` |
| `Direction` | `Long` |
