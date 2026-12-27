# Estratégia de Arrays de Correlação
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Esta estratégia calcula uma matriz de correlação deslizante para até seis ativos. Registra os níveis de correlação usando limiares configuráveis para ajudar a avaliar as relações entre ativos. A estratégia é apenas de análise e não executa operações.

A tabela define o contrato executável comum a C# e Python. Valores numéricos publicados são preservados; valores ausentes da descrição original são decisões explícitas de implementação. As regras esclarecem cálculos e momentos de execução ambíguos.

## Regras de cálculo e execução

Só velas novas concluídas atualizam resultados. Entradas incompletas, repetidas ou anteriores mantêm o estado. C# e Python calculam igualmente; o módulo não registra ordens de negociação.

```text
at most 6 distinct securities; default empty selection = strategy.Security
accept only new finished candles for each security
a matrix row requires all selected securities at exactly the same UTC open time
window = last LookbackPeriod complete rows of raw closes (no forward fill)
rho(X,Y) = sum((X-mean(X))*(Y-mean(Y))) / sqrt(sum((X-mean(X))^2)*sum((Y-mean(Y))^2))
constant column or insufficient rows => undefined (null)
levels: rho >= PositiveStrong/Medium/Weak => +3/+2/+1
        rho <= NegativeStrong/Medium/Weak => -3/-2/-1; otherwise 0
publish correlation, signed strength and SnapshotTime; no orders
```

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `CandleType` | `5 Minutes` |
| `LookbackPeriod` | `100` |
| `PositiveWeak` | `0.3` |
| `PositiveMedium` | `0.5` |
| `PositiveStrong` | `0.7` |
| `NegativeWeak` | `-0.3` |
| `NegativeMedium` | `-0.5` |
| `NegativeStrong` | `-0.7` |
| `Securities` | `[]` |
