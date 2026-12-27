# Ema Grid Martingale Cooldown — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Dois cruzamentos EMA simultâneos iniciam grade long; níveis limitados desde última compra, martingale opcional e saída acima da média com pausa.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
start = flat && simultaneous up-crosses of EMA pairs && barsSinceGridClose>CooldownBars
add = levels<MaxLevels && C<=lastActualBuy-GridStepPips*pip
pip = PipSize>0 ? PipSize : PriceStep
quantity = Volume*(IsMartingaleEnabled ? MartingaleMultiplier^levels : 1), bounded by MaxVolume and VolumeStep
exit = C>=actualWeightedAverage+ExitBufferPips*pip
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `FastEmaLength1` | `9` |
| `SlowEmaLength1` | `21` |
| `FastEmaLength2` | `20` |
| `SlowEmaLength2` | `50` |
| `GridStepPips` | `100` |
| `PipSize` | `0` |
| `IsMartingaleEnabled` | `false` |
| `MartingaleMultiplier` | `2` |
| `MaxLevels` | `5` |
| `CooldownBars` | `10` |
| `ExitBufferPips` | `20` |
