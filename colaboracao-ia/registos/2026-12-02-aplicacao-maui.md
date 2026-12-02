# 2026-12-02 — Acrescentar a aplicação MAUI ao repositório

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`, a partir de `main` em `21226fe`
- Pedido / objetivo: juntar ao repositório uma pasta com a aplicação .NET MAUI e organizar o README.
- Estado: concluído (à espera de revisão)
- PR, se existir: a abrir a partir de `feature/aplicacao-maui`

## Alterações e razão

Copiou-se a aplicação .NET MAUI, desenvolvida num repositório local separado, para a pasta `aplicacao/`, sem pastas de compilação. É uma aplicação de demonstração independente: não usa ainda a API nem o projeto `src/Clients/SchoolGether.Mobile`. As capturas de ecrã passaram para `docs/images/app-mockups/`. O README principal ganhou uma secção sobre a aplicação e `aplicacao/README.md` descreve funcionalidades, execução e estrutura.

Não se publicaram as contas de demonstração nem o documento Word do projeto.

## Ficheiros

- `aplicacao/` — código da aplicação MAUI e documentação técnica.
- `aplicacao/README.md` — apresentação da aplicação.
- `docs/images/app-mockups/` — capturas de ecrã.
- `README.md` — secção «A aplicação».

## Verificação

- Comando ou fluxo executado: `dotnet build -f net10.0-android` no repositório de origem; login e página inicial testados no emulador Android.
- Resultado observado: compilação sem erros; login e página do aluno a funcionar.
- Verificações não executadas e razão: não se compilou a partir da pasta `aplicacao/` deste repositório nem a versão Windows nesta sessão.

## Limitações, falhas e trabalho pendente

Os dados são locais ao dispositivo e não há ligação à API. Há duas bases móveis no repositório (`aplicacao/` e `src/Clients/SchoolGether.Mobile`); a equipa deve decidir qual manter.

## Integração e publicação

Enviado para o ramo `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

A equipa revê e integra o PR em `main`.
