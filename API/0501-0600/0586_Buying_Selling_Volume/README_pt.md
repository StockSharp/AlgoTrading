# Buying Selling Volume Strategy

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Volumes comprador e vendedor são estimados por OHLC: `buy = volume × (close − low) / (high − low)`, `sell = volume − buy`; intervalo zero divide igualmente. Pressão é `abs(buy − sell)`. O limite é sua SMA de `Length` mais `StdDev` desvios populacionais, incluindo o valor atual. VWAP semanal pondera `(high + low + close) / 3` por volume e reinicia segunda-feira às 00:00 UTC. Pressão estritamente acima do limite, compras dominantes e fechamento acima do VWAP definem `+Volume`; vendas dominantes e fechamento abaixo definem `−Volume`, inclusive reversão completa.

ATR de Wilder é fixado na entrada; níveis usam o preço médio realmente executado. `ProfitTargetLong`, `StopLossLong`, `ProfitTargetShort` e `StopLossShort` são percentuais do ATR: 100 vale um ATR, não 100% do preço. Velas posteriores concluídas testam high/low; stop tem prioridade se ambos forem tocados. Uma ordem a mercado fecha toda a posição após a vela. São estimativas OHLC e saídas por vela, não dados do agressor nem proteção intravela.

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `Length` | `20` |
| `StdDev` | `2` |
| `AtrLength` | `14` |
| `ProfitTargetLong` | `100` |
| `StopLossLong` | `1` |
| `ProfitTargetShort` | `100` |
| `StopLossShort` | `5` |
| `CandleType` | `00:01:00` |
