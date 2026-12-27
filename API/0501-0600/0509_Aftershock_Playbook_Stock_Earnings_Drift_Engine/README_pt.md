# Estratégia Aftershock Playbook

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

A estratégia **Aftershock Playbook** interpreta um movimento de preço excepcionalmente grande em uma única vela como aproximação de uma surpresa de resultados e acompanha a deriva subsequente. Ela usa apenas velas de mercado e não requer uma fonte externa de resultados.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
jump := C-C[-1]
L := jump>ATR(AtrLength)*SurpriseThreshold
S := jump<-ATR(AtrLength)*SurpriseThreshold
X_L := jump<-ATR*AtrMultiplier
X_S := jump>ATR*AtrMultiplier
cooldown_scope := entries_and_signal_exits
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

O salto do preço é a aproximação documentada para surpresa nos resultados; não é usado calendário externo.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| AtrMultiplier | 1.0 |
| AtrLength | 14 |
| SurpriseThreshold | 1.0 |
| CandleType | 30 min |
| CooldownBars | 10 |

## Código-fonte

- [C#](CS/AftershockPlaybookStrategy.cs)
- [Python](PY/aftershock_playbook_stock_earnings_drift_engine_strategy.py)
