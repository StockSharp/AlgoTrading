# Estratégia de Rompimento Diário com Sombra Diária
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia opera rompimentos diários usando as duas últimas velas diárias completas. Fecha qualquer posição aberta no início de cada novo dia.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Os indicadores avançam apenas com velas concluídas. As ordens cobrem toda a diferença entre o alvo e a posição realmente executada, aguardando o término da ordem anterior. C# e Python usam as mesmas regras.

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

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 Days` |
