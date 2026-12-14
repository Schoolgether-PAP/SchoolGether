# Chat, tarefas e contas Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Disponibilizar Chat pesquisável, tarefas por disciplina com entregas/feedback e troca de contas autenticadas no site.

**Architecture:** Preservar a API única e os contextos académicos autorizados. Módulos novos com persistência EF isolada por instituição, contratos/clientes partilhados e componentes Blazor próprios. Sessão ativa com geração que invalida pedidos antigos e arquivo local de refresh tokens separado por conta/API.

**Tech Stack:** .NET 10, Blazor WebAssembly, MySQL 8/Oracle EF Core 10, xUnit, IndexedDB e Web Locks.

**Spec:** docs/superpowers/specs/2026-12-04-chat-tasks-multiple-accounts-design.md, aprovado em 06/12/2026.

## Global Constraints

- Sem dependências novas sem justificar; português em recursos; clientes só referenciam Contracts/ApiClient.
- Não publicar nem migrar produção nesta implementação; demonstração local com dados fictícios.
- Preservar pedidos de criação incertos, rascunhos e isolamento entre contas/instituições.
- AcademicAssignment é atribuição docente, não tarefa. Não reutilizar tabelas de suporte.
- O pedido atual é o site; contratos/API ficam partilhados. Ecrãs MAUI seguem a especificação e devem ter o seu estado explicitamente reportado, sem presumir execução nativa.

## Review Focus

- Alteração/remoção de vínculo académico durante pesquisa/envio: negar acesso no servidor.
- Resposta HTTP após trocar conta: nunca mostrar dados da conta anterior.
- Reenvio após timeout: não duplicar conversa, mensagem, tarefa ou entrega.
- IDs de outra instituição/aluno: não revelar mensagens, tarefas ou feedback.
- Refresh concorrente entre separadores e logout: não restaurar credencial revogada nem perder tokens rotativos.

### Task 1: Contas simultâneas e interface

**Files:** Shared/SchoolGether.ApiClient/Identity, Web/Identity, Layout/WorkspaceAccountMenu.razor, Institutional/Platform menus se necessário, wwwroot JS e recursos; testes ApiClient/Web/JS correspondentes.
**Interfaces:** Preservar IdentitySession public API consumida pelos clientes; acrescentar operações de lista/troca/adição/remoção de contas com estado busy e geração. Componentes de chat/tarefas serão desmontados ao mudar Account.Id. Sem dependência dos módulos novos.

- [x] Escrever testes de adição falhada preservando conta anterior, troca/expiração, geração após resposta tardia, logout individual/todas, persistência/refresh coordenado; observar RED.
- [x] Implementar arquivo IndexedDB por conta e origem da API; JWT de acesso em memória, perfil validado por servidor, bloqueio por conta entre separadores e caminho seguro sem Web Locks. Integrar menu e reautenticação sem palavras-passe guardadas.
- [x] Confirmar rascunhos/pedidos incertos antes de trocar, preservar mecanismos existentes. Executar testes focados e build Web; registar resultados.

### Task 2: Chat completo

**Files:** novos diretórios Conversations nas quatro camadas backend, Contracts/Conversations, ApiClient/Conversations, Web/Conversations; integração Program/DbContext/MemberWorkspace; testes Domain/API/ApiClient/Web.
**Interfaces:** ConversationsApiClient com operações ListAsync(search,page,size), RecipientsAsync(search,page,size), OpenAsync(recipientId,clientId), MessagesAsync(conversationId,beforeId,pageSize), SendAsync(conversationId,clientId,text), usando IdentitySession.ExecuteAuthorizedAsync. Modelos DTO próprios definidos pelo módulo. Diretório académico de interlocutores deve estar na fronteira Academic e revalidar vínculos atuais.

- [x] Escrever testes antes da implementação: pares autorizados, isolamento e perda de vínculo, pesquisa no nome/texto só das conversas autorizadas, duplicados/idempotência e paginação; observar RED.
- [x] Implementar domínio, serviço, stores/escopos EF, contratos/clientes/controlador com ProblemDetails e recursos. Aplicar filtros e índices; preparar modelo para migração única depois dos dois módulos.
- [x] Implementar lista/pesquisa/nova conversa/histórico/envio e paginação, polling 5 s visível, cancelamento e geração. Manter texto após envio incerto; estados vazios/erros; não usar HTML de mensagens.
- [x] Integrar MemberWorkspace apenas no ramo chat, executar testes/build focados e registo.

### Task 3: Tarefas completas

**Files:** novos diretórios Coursework nas quatro camadas backend, Contracts/Coursework, ApiClient/Coursework, Web/Coursework; testes Domain/API/ApiClient/Web e migração EF conjunta no final.
**Interfaces:** CourseworkApiClient com ListAsync(year,unitId,page,size), CreateAsync(input), UpdateAsync(id,version,input), PublishAsync/ArchiveAsync(id,version), SubmissionAsync(taskId), SaveSubmissionAsync(taskId,input), SubmitAsync(taskId,version,clientId), SubmissionsAsync(taskId,page,size), FeedbackAsync(taskId,studentId,version,text). DTOs próprios do módulo; contextos via LearningContextApiClient/ILearningContextDirectory existentes.

- [x] Escrever testes de rascunho/publicação, autorização docente/aluno, entrega única/imutável após envio, prazo UTC e atraso, feedback privado, idempotência e versão; observar RED.
- [x] Implementar domínio/serviços/escopos EF/controladores/contracts/clientes. Nenhuma lista é global; autorização por instituição/contexto atual e autor.
- [x] Implementar seletor de ano, barra Todas/disciplinas por ID, paginação, criação/edição/publicação/arquivo e entrega/feedback. Fuso explícito e descarte de rascunhos com confirmação.
- [x] Integrar MemberWorkspace apenas no ramo tasks, executar testes e build. Depois da conclusão do modelo Chat, gerar uma migração EF para ambos os módulos e verificar isolamento e esquema temporário.

### Task 4: Integração e revisão

- [x] Rever cada diff de forma independente e corrigir problemas importantes; testes afetados após correções.
- [x] Rever migração/modelo EF e executar API real local/base temporária; percursos docentes/alunos, filtro e pesquisa, troca de contas e ecrã móvel.
- [x] Atualizar colaboracao-ia/ESTADO.md e registos, indicar diferenças entre implementado/testado/publicado. Commit/push do ramo fonte com revisão, sem merge ou publicação automática.

## Coordenação e execução

O utilizador autorizou prosseguir; detalhes de implementação delegados. Executar por subagentes conforme skill, sem nova aprovação do mesmo âmbito. Task 1 não edita MemberWorkspace diretamente; coordena alterações com Task 2. Task 2 e Task 3 coordenam Program/DbContext/MemberWorkspace: adicionar apenas o respetivo módulo, sem substituir ficheiros inteiros; Task 3 gera a migração após modelo Chat concluído. Não executar builds .NET concorrentes no mesmo obj/bin. Cada agente regista RED/GREEN e reporta ficheiros/testes/limitações; commits exclusivamente dos seus ficheiros, index coordenado pelo controlador.

Entrega fonte: commit `707cdc4`, PR https://github.com/Schoolgether-PAP/SchoolGether/pull/28 para `feature/workspace-header-approved`, sem merge ou publicação automática. CI consultável nas verificações da PR. Demonstração local e resultados no registo de colaboração.
