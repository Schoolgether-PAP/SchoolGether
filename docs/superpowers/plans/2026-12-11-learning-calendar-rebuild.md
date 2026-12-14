# Reconstrução pedagógica Implementation Plan

> **For agentic workers:** executar com subagent-driven-development, tarefas independentes e revisão por tarefa. Sem commits automáticos.

**Goal:** Completar os três percursos pedagógicos no site.
**Architecture:** Reutilizar os módulos existentes; alterar contratos e persistência apenas onde as capacidades novas o exigirem. Estado de formulário explícito e componentes visuais consistentes.
**Tech Stack:** .NET 10, Blazor WASM, EF Core/MySQL, xUnit.
**Spec:** docs/superpowers/specs/2026-12-11-learning-calendar-rebuild.md.

## Global Constraints

- Respeitar instituições e contexto académico; recursos em português.
- Planificações privadas por omissão e publicação explicitamente escolhida.
- Ficheiros privados: um anexo, 10 MiB, quota partilhada de 100 MiB.
- Calendário Europe/Lisbon, propostas docentes aprovadas pelo administrador.
- Sem dependências novas, produção, commit ou push.

## Review Focus

- Publicação/retirada e clientes anteriores não expõem planificações privadas.
- Filtros aplicados antes da paginação e sem cruzar instituições.
- Rascunhos/ficheiros/pedidos incertos não desaparecem ao navegar.
- Eventos de vários dias e limites mês/semana/fuso.
- Teclado, menu secundário, temas e 390px.

### Task 1: Planificações completas

- [x] Testar primeiro publicação, retirada, legado privado, leitura de aluno e isolamento.
- [x] Acrescentar estado de publicação ao domínio, contratos, serviço, persistência e migração EF aditiva; parâmetros opcionais compatíveis preservam estado em atualização antiga.
- [x] Pesquisa/contexto/estado antes de paginar; navegação discente e UI completa, com leitura, criação, edição, arquivo, publicação e proteção de rascunho.
- [x] Testar módulos afetados e pedir revisão.

### Task 2: Biblioteca de materiais

- [x] Acrescentar pesquisa/contexto/estado à API e cliente, antes de paginar, e testar isolamento/filtros.
- [x] Refazer listagem, detalhe e formulário, preservando anexos, idempotência e controlo de conta.
- [x] Confirmar descarte/arquivo, expor erros e testar percursos afetados; revisão.

### Task 3: Calendário visual e integração

- [x] Testar projeção de datas, intervalo paginado e recuperação de formulários.
- [x] Implementar grelha mês/semana, Hoje, seleção/detalhe, agenda e formulário com as permissões já existentes.
- [x] Impedir navegação destrutiva e preservar operações pendentes/conflitos.
- [x] Rever os três módulos, compilar e executar testes focados, preparar migração temporária e demonstração atualizada.
- [x] Verificar professor/aluno/admin em desktop/móvel, documentar evidência e limites.
