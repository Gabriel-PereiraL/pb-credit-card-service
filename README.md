# Cartão de crédito

Consome `PropostaGerada` e registra a emissão simulada dos cartões.

Tecnologias: ASP.NET Core/.NET 10, EF Core, SQLite, RabbitMQ.Client e xUnit.

## Execução

A solução completa requer os três repositórios irmãos e Docker Compose v2 com containers Linux. Consulte o [procedimento central](https://github.com/Gabriel-PereiraL/pb-customer-service#execução-completa). O Compose está no serviço de clientes.

Para executar individualmente, com SDK .NET 10 e RabbitMQ disponível:

```sh
dotnet run --project src/CreditCardService --urls http://localhost:5083
dotnet build -c Release
dotnet test -c Release
```

## Endpoint

`GET /api/v1/cartoes/{clienteId}`

Retorna 200 com lista de cartões. Lista vazia pode indicar negativa ou processamento ainda pendente.

## Configuração

| Variável | Padrão fora do Docker |
|---|---|
| `Database__Path` | `data/cards.db` |
| `RabbitMq__Host` | `localhost` |
| `RabbitMq__Port` | `5672` |
| `RabbitMq__Username` | `pb_local` |
| `RabbitMq__Password` | `pb_local` |
| `ASPNETCORE_URLS` | Definido pela execução |

O caminho SQLite é relativo ao diretório de execução. O Compose usa volume próprio em `/data`. Credenciais padrão são descartáveis para uso local.

## Decisões e hipóteses

- Score 0–100: nenhum cartão. 101–500: um cartão de R$ 1.000. 501–1000: dois cartões de R$ 5.000 cada.
- A emissão de dois cartões em toda a faixa superior é uma hipótese explícita: o teto de dois não define critério intermediário.
- O status recebido deve ser coerente com o score. Versão e identificadores obrigatórios são validados.
- A emissão do conjunto é transacional. Índice único por proposta e posição impede repetição do mesmo cartão.
- Reentrega com emissão equivalente termina sem novas inserções. Alteração incompatível com emissão existente é rejeitada.
- Retry: tentativa inicial e três retentativas em 1, 2 e 4 segundos. Contrato inválido segue diretamente à DLQ; demais exceções recebem tentativas limitadas.
- Fila `pb.cards`; DLQ `pb.cards.dlq`.

## Mensageria e testes

O consumidor usa ack manual, prefetch 1 e um escopo de dependências por tentativa. O retry cobre o processamento; falhas de ack/nack sinalizam a recriação da conexão, sem repetir o processamento dentro do mesmo callback. Campos obrigatórios ausentes no JSON são rejeitados. Reconecta após desconexão, com intervalo de três segundos. O contador de tentativas é local à entrega e reinicia após queda do processo. A mensagem rejeitada sem requeue é encaminhada pelo DLX à DLQ.

Os [contratos e a topologia](https://github.com/Gabriel-PereiraL/pb-customer-service/blob/main/docs/contratos.md) e o [roteiro manual](https://github.com/Gabriel-PereiraL/pb-customer-service/blob/main/docs/verificacao-manual.md) ficam centralizados. A suíte contém testes unitários e de integração local com SQLite em memória, identificados pela categoria Integration. As falhas de ack/nack são simuladas com recursos nativos do .NET, sem broker. Testes automatizados não substituem a verificação do broker real.

## Limitações

Sem outbox ou inbox dedicada. A idempotência protege os registros locais por chaves de negócio, sem promessa de transporte exatamente uma vez. A proteção usa o identificador da proposta: outro identificador de proposta representa outra operação. O produtor normal garante uma proposta por cliente; eventos forjados com novos identificadores não estão cobertos por essa hipótese. Não há emissão externa, PAN, CVV ou fatura.

SQLite e `EnsureCreated` simplificam a execução, mas não fornecem estratégia de evolução de schema ou escala horizontal. Não há autenticação nem infraestrutura de produção. Falhas permanentes não classificadas especificamente também recebem as tentativas limitadas antes da DLQ.
