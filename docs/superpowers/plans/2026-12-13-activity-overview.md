# Activity Overview Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Disponibilizar Atividade com tarefas, prazos, avaliações e eventos reais, abrindo os detalhes por clique na linha.

**Architecture:** Projeção de leitura no módulo Coursework, contratos/API tipada partilhados e componente Web que agrega calendário existente. Sem persistência nova.

**Tech Stack:** .NET 10, EF Core 10/MySQL 8, Blazor WASM, xUnit.

**Spec:** docs/superpowers/specs/2026-12-13-activity-overview-design.md

## Global Constraints

- Sem tabelas/migrações, dependências novas, alterações MAUI, notificações push, cobrança ou publicação online.
- Seis linhas por grupo; sete dias de calendário em Europe/Lisbon.
- Autorização por instituição, docente e matrícula ativa, sem conteúdo privado desnecessário.
- Preservar alterações preexistentes; sem commit/push nesta continuação.

## Review Focus

- Mudança de conta durante HTTP pendente não restaura resultados anteriores: teste de ciclo de vida Web.
- Falha de um grupo conserva outro confirmado e não gera falso vazio: teste Web.
- Nota zero, menções e comentário sem escala: percurso HTTP com avaliação e leitura própria.
- Total superior a seis, ordenação e exclusão de outras instituições/contextos: teste HTTP.
- Destino fora da primeira página ou entretanto removido: testes de navegação por id e erro autorizado.

### Task 1: Projeção Coursework, contrato e cliente

Files: novos `Application/Coursework/CourseworkActivity.cs`, `Infrastructure/Coursework/CourseworkActivityStore.cs`, `Contracts/Coursework/CourseworkActivityContracts.cs`; controller e cliente existentes; `tests/SchoolGether.Api.IntegrationTests/CourseworkActivityTests.cs`.

- [x] Escrever e executar teste HTTP que falha por endpoint inexistente; dados de aluno/docente, entrega, avaliação zero e isolamento.
- [x] Implementar contrato descrito na especificação, projeção SQL autorizada e cliente `ActivityAsync(string year, CancellationToken ct = default)`.
- [x] Verificar contagens, limite, invalidação académica e erros de entrada no mesmo percurso real, incluindo Oracle MySQL 8 temporário.

### Task 2: Atividade Web e destinos

Files: novos `Web/Activity/ActivityOverview.razor`, `.razor.cs`, `.razor.css`, `ActivityMessages.cs/.resx`; `Identity/MemberWorkspace.razor`, `Coursework/CourseworkWorkspace.razor`, `Calendar/SchoolCalendar.razor.cs`; testes Web.

- [x] Escrever testes de resultados, falhas parciais e troca de conta; executar falha antes da implementação.
- [x] Implementar resumos por papel e ano, atualização, estados confirmados e cancelamento.
- [x] Integrar callbacks para detalhe via id com nova consulta autorizada; preservar guardas de rascunho existentes.
- [x] Executar testes focados Web/cliente e compilar Release.

### Task 3: Revisão e demonstração

- [x] Revisão independente das mudanças desta entrega, corrigindo achados acionáveis.
- [x] Preparar demonstração local com dados fictícios, confirmando projeções de professor/aluno na inicialização.
- [ ] Verificar visualmente professor/aluno, clique, móvel e tema. Pendente: CUA recusou observar o URL local por política; sem contorno por outra ferramenta.
- [x] Atualizar estado/documentação e comunicar limites/seguinte passo concreto.
