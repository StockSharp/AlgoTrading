# Earnings Splits Dividends — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Assina notícias e filtra palavras inteiras de resultados, desdobramentos e dividendos com controles separados, deduplicação e registro. Sem ordens.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
categories = earnings/earning | split/splits | dividend/dividends
tokenization = lowercase ASCII letters, whole words
accept = enabled category && (market-wide || same Security)
identity = news.Id ?? (ServerTime,Security,Headline)
EvaluateNews -> bool; AnnouncementCount; LastHeadline; information log; no orders
```

C# e Python publicam os mesmos resultados. Observações concluídas são sincronizadas pelo horário de publicação. O módulo informa dados sem enviar ordens.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `IsEarningsEnabled` | `true` |
| `IsSplitsEnabled` | `true` |
| `IsDividendsEnabled` | `true` |

