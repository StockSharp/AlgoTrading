# Bitcoin Futures–Spot Tri-Frame
[English](README.md) | [Русский](README_ru.md) | [中文](README_zh.md) | [Español](README_es.md) | [Deutsch](README_de.md) | [日本語](README_ja.md)

Negocia o futuro pelo spread bruto `F − S` contra um `SpotSecurity` distinto, cotado na mesma moeda. `Security` deve ser o futuro e ambos os fluxos devem fornecer velas concluídas. As aberturas UTC precisam coincidir; preços ausentes não são preenchidos.

Cada um dos três intervalos calcula média e desvio padrão populacional de `Length` amostras, incluindo a última concluída. O segundo e o terceiro intervalo devem crescer e ser múltiplos inteiros do intervalo base. Um intervalo superior só termina com todos os pares de origem e sua fronteira final presentes. Entre fechamentos, mantém seu último Z-score concluído; intervalos incompletos não sinalizam.

Três valores estritamente acima de `ZThreshold` definem `+Volume`; três abaixo de `−ZThreshold` definem `−Volume`. Caso contrário, não há nova direção. A reversão negocia toda a diferença em relação à posição realmente executada. `HoldDays` encerra o saldo após dias corridos desde a primeira execução. As proteções nativas opcionais `TakeProfitPercent` e `StopLossPercent` usam as execuções reais do futuro; zero desativa cada proteção.

O prazo de manutenção é verificado nas velas futuras concluídas mesmo se as cotações à vista pararem. A vela de saída não reabre a posição; as saídas nativas de proteção usam ordens a mercado.

## Parâmetros e valores padrão

| Parâmetro | Valor padrão |
|---|---|
| `SpotSecurity` | `null` |
| `Length` | `20` |
| `ZThreshold` | `1` |
| `SecondTimeFrame` | `00:05:00` |
| `ThirdTimeFrame` | `00:15:00` |
| `HoldDays` | `5` |
| `TakeProfitPercent` | `0` |
| `StopLossPercent` | `0` |
| `CandleType` | `00:01:00` |
