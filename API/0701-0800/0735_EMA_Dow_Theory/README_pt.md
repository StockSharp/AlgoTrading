# EMA Dow Theory — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Pivôs com SwingLength barras de cada lado; EMA47≥50 e rompimento da máxima confirmada compra, inverso abre short.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
confirmed swing = unique high/low with SwingLength observations on both sides
long = EMA(C,FastEmaLength)>=EMA(C,SlowEmaLength) && C>lastConfirmedHigh
short = EMA(C,FastEmaLength)<EMA(C,SlowEmaLength) && C<lastConfirmedLow
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `47` |
| `SlowEmaLength` | `50` |
| `SwingLength` | `6` |
