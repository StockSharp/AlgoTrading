# EMA Crossover Take Profit — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Cruzamentos EMA20/50, EMA200 de referência; quatro alvos da faixa-sinal desde execução e stop de 3%. Encerramento total.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
entry = EMA20/EMA50 crossover; reference = EMA(C,ReferenceEmaLength)
range = signalHigh-signalLow; target_i = A+sign(position)*range*TargetMultiplier_i
exit = any target reached || adverse A*StopLossPercent/100
CandleDirection = sign(EMA20-EMA50)
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

Velas concluídas são verdes com EMA rápida ≥ lenta e vermelhas caso contrário.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength` | `20` |
| `SlowEmaLength` | `50` |
| `ReferenceEmaLength` | `200` |
| `TargetMultiplier1` | `1` |
| `TargetMultiplier2` | `2` |
| `TargetMultiplier3` | `3` |
| `TargetMultiplier4` | `4` |
| `StopLossPercent` | `3` |
