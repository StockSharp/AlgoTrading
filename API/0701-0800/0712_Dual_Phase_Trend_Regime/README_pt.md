# Dual Phase Trend Regime — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Reajusta periodicamente regimes de volatilidade e combina mudanças de regime com cruzamentos selecionáveis de inclinações de regressão.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
return = C/prior(C)-1
volatility = SMA(SD(return,VolatilityPeriod),Smoothing)
threshold = mean(last CurrentPeriod volatility), refit after RefitInterval intervening observations
highRegime = volatility>threshold
regimeSignal = regime changed ? sign(highRegime ? fastRegressionSlope : slowRegressionSlope) : 0
oscillatorSignal = cross(fastRegressionSlope-slowRegressionSlope,0)
SignalSource = Both | Regime | Oscillator
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `VolatilityPeriod` | `20` |
| `CurrentPeriod` | `50` |
| `RefitInterval` | `10` |
| `Smoothing` | `5` |
| `FastLength` | `10` |
| `SlowLength` | `30` |
| `SignalSource` | `Both` |
| `TradeDirection` | `Both` |
