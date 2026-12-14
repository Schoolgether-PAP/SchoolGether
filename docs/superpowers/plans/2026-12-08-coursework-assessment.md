# Avaliação configurável Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Avaliar entregas com escalas numéricas ou por menções definidas pelo professor.
**Architecture:** Estender Coursework sem duplicar atividades. Configuração imutável publicada na tarefa; resultado e feedback na resposta, com versões e autorização existentes.
**Tech Stack:** .NET 10, EF Core/MySQL, Blazor WASM, xUnit.
**Spec:** docs/superpowers/specs/2026-12-08-coursework-assessment-design.md (aprovada pelo utilizador em 08/12).

## Global Constraints

- Escala por tarefa, fixa após publicar; numérica ou menções; apenas feedback por omissão.
- Nome e menções 1–80 caracteres; 2–20 menções distintas; números entre -1000000 e 1000000, precisão 0–2, sem arredondar.
- Avaliação só de entregas concluídas; proprietário autorizado; aluno vê só a própria; visível ao guardar.
- Preservar dados anteriores e feedback de clientes antigos; sem publicação/produção.
- Sem dependências novas; recursos PT; primeira etapa Web/API, MAUI posterior conforme prioridade aprovada.

## Review Focus

- Zero distinto de nota ausente e decimais não representáveis rejeitados.
- Feedback por cliente antigo não apaga nota.
- Pedidos de versão antiga não sobrescrevem correções posteriores.
- Troca de conta/paginação não descarta rascunhos nem aceita respostas tardias.
- Migração conserva entregas, comentários e ficheiros anteriores.

### Task 1: Domínio e API de avaliação

**Files:** Domain/Coursework/CourseworkAssessment.cs; Application/Coursework/CourseworkAssessmentService.cs; Infrastructure/Coursework/CourseworkPersistence.cs; Contracts/Coursework/CourseworkAssessmentContracts.cs; Api/Coursework/CourseworkController.cs; testes Domain/API.
**Interfaces:** CourseworkScale(Kind,Name,Minimum,Maximum,DecimalPlaces,Labels); ConfigureScaleAsync(id,version,scale); AssessAsync(id,student,version,number,label,feedback,remove).

- [ ] Escrever testes de escala inválida, fixação após publicar, zero, precisão, menções e entrega obrigatória; executar e observar falha.
- [ ] Implementar valor de escala validado, configuração JSON na tarefa e nota/menção na resposta.
- [ ] Adicionar endpoints GET tarefa, PUT escala, PUT avaliação, POST remoção; preservar endpoint feedback.
- [ ] Mapear colunas, ampliar guarda de escrita apenas para operações novas e gerar migração aditiva EF.
- [ ] Testar percurso HTTP, autorização, isolamento, versão, remoção, compatibilidade e migração temporária.

### Task 2: Cliente e interface

**Files:** ApiClient/Coursework/CourseworkApiClient.cs; Web/Coursework/CourseworkAssessmentScale.razor; CourseworkAssessmentEditor.razor; CourseworkWorkspace.razor; recursos e testes Web/ApiClient.
**Interfaces:** CourseworkScaleResponse; CourseworkScaleRequest(RowVersion,Scale); CourseworkAssessmentRequest(RowVersion,Number,Label,Feedback); retorno usa campos opcionais AssessmentNumber,AssessmentLabel.

- [ ] Testar rotas autenticadas, preservação de zero, escala e resultado nas respostas.
- [ ] Implementar configuração em tarefa rascunho e editor por entrega; aluno consulta escala/resultado.
- [ ] Preservar pedido incerto e rascunhos; versão atual impede regravação antiga; confirmar retirada de nota/avaliação.
- [ ] Testar comportamentos essenciais de formulário, conflitos e conta.

### Task 3: Verificação e demonstração

- [ ] Compilar API/Web Release e executar suites afetadas, verificar modelo EF.
- [ ] Executar migração em MySQL temporário preservando dados legados.
- [ ] Rever alterações independentemente e resolver problemas concretos.
- [ ] Criar demonstração isolada atualizada sem substituir a seleção aberta pelo utilizador; verificar professor/aluno e móvel.
- [ ] Atualizar documentação de funcionamento, estado e evidência; manter publicação pendente.

Execução: direta nesta sessão; revisão independente final. A autorização do utilizador para implementar a proposta foi recebida antes deste plano.

## Retoma em 11/12/2026

Implementação das tarefas 1 e 2 presente e revista sem bloqueadores. Evidência anterior de MySQL preservada em C:/PAP/artifacts/assessment-mysql.log. Nesta retoma: domínio (9), ApiClient/IdentitySession selecionados (31), Web (76) e percurso HTTP (1) aprovados; Release Web compilada; verificados professor/aluno, nota corrigida, comentário e conta adicional no navegador. Atualizadas documentação funcional, estado e registo. O percurso móvel da avaliação não foi repetido nesta continuação; a caixa agregada de demonstração mantém-se pendente até essa verificação. Sem publicação/produção.
