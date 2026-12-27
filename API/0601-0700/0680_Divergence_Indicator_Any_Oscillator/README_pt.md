# Divergence Indicator Any Oscillator — Estratégia

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Detecta divergências regulares e ocultas opcionais de preço/RSI entre pivôs confirmados dentro do intervalo permitido.

### Regras e fórmulas

As fórmulas definem detalhes antes ambíguos de confirmação, filtros, volume e prioridade de saída.

```text
regularBull = pivotLow<previousLow && RSI>previousRSI
hiddenBull = pivotLow>previousLow && RSI<previousRSI
regularBear = pivotHigh>previousHigh && RSI<previousRSI
hiddenBear = pivotHigh<previousHigh && RSI>previousRSI
MinRange<=distance<=MaxRange; hidden signals require IsHiddenEnabled
```

C# e Python processam velas concluídas. `C/O/H/L/V` são fechamento/abertura/máxima/mínima/volume; `A` é o preço médio real de entrada. Cruzamentos exigem a observação anterior. Ordens alcançam o alvo completo desde a posição real. A proteção é verificada no fechamento e envia ordem a mercado, sem garantir o preço do limite. Saídas têm prioridade. Datas e sessões usam UTC e OpenTime. Percentuais: `1 = 1%`.

Médias usam observações concluídas; EMA inicia pela SMA. SD é o desvio populacional e regressões usam índices das observações. Períodos superiores exigem blocos completos e mantêm o último valor concluído. Pivôs aguardam todas as barras de confirmação à direita.

### Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `1 min` |
| `PivotLeft` | `5` |
| `PivotRight` | `5` |
| `MinRange` | `5` |
| `MaxRange` | `60` |
| `RsiLength` | `14` |
| `IsHiddenEnabled` | `true` |
