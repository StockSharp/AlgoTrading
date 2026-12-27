# Estratégia Anands

[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

O viés compara o fechamento de ontem com a faixa do dia completo anterior. Um fechamento não pode sair da máxima ou mínima do próprio dia.

## Regras de negociação

As fórmulas abaixo definem entradas, saídas e gestão da posição. Os nomes correspondem às configurações públicas das duas implementações.

C, O, H, L e V são fechamento, abertura, máxima, mínima e volume da vela concluída. L / S abrem compras / vendas; X_L / X_S encerram toda a posição correspondente. E é o preço médio real de entrada.

```text
bias := yesterday.C>preceding_day.H ? +1 : yesterday.C<preceding_day.L ? -1 : 0
L := bias=+1 && latest_finished.C>preceding_intraday.H
S := bias=-1 && latest_finished.C<preceding_intraday.L
required := two_complete_UTC_days
opposite_signal => reverse_full_position_or_flat_during_cooldown
IsBreakoutStopEnabled && C beyond opposite_entry_candle_edge => target=0
```

## Dados e execução

Os sinais usam velas concluídas e histórico formado. As quantidades consideram posições realmente executadas; uma reversão completa inclui liquidar a exposição existente. São respeitados os limites e passos de volume do instrumento.

## Parâmetros padrão

| Parâmetro | Padrão |
|---|---|
| CooldownBars | 10 |
| CandleType | 15 min |
| IsBreakoutStopEnabled | false |

## Código-fonte

- [C#](CS/AnandsStrategy.cs)
- [Python](PY/anands_strategy.py)
