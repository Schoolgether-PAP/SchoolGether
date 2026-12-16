# Correções UX e configuração escolar — Implementation Plan

**Goal:** Aplicar os pedidos do utilizador ao site publicado e corrigir os percursos identificados na análise.
**Architecture:** Conservar Blazor/.NET 10/API única e isolamento por instituição; sem dados escolares simulados na interface.
**Tech Stack:** Blazor WASM, CSS, ASP.NET Core, EF/MySQL.
**Spec:** C:/PAP/artifacts/schoolgether-ux-audit-20261214/analise-e-proposta.md

## Global Constraints
- Português, Public Sans e identidade SchoolGether existentes.
- Preservar master, guardas de rascunhos e permissões; credenciais apenas em artefactos privados ignorados.
- Curso Informática de Gestão, 12.º, ano letivo 2026/2027.
- Pedido de 15/12 exige executar as modificações; não repetir aprovação do desenho.

## Review Focus
- Aluno não recebe criação/planificação; docente sem contexto não inicia criação impossível.
- Abrir Tarefas recebe ano válido e Materiais conserva disciplina/turma.
- Definições e menus funcionam em claro/escuro e com teclado.
- Listas reais vazias/preenchidas mantêm estados e paginação corretos.
- Publicação não revela segredos nem altera identidade do master.

## Tasks
- [x] Página pública: Marketing/index.html, contactos.html e assets. Fotografia fornecida, headline exata, remover Depoimentos, telefone, logos oficiais monocromáticos. Conferir HTML/links/assets e layout.
- [x] Navegação: Identity/MemberWorkspace.razor, Layout/WorkspaceAccountMenu e CSS. Corrigir binding do ano, conta/definições no sidebar, navegação Student e backdrop. Testes Web focados antes/depois.
- [x] Tarefas/materiais: CourseworkWorkspace e TeachingMaterials com CSS e recursos. Estados diretos inspirados Teams, listas por data, biblioteca clara, contexto e mensagens por perfil, criação só com contexto. Testes Web focados e build.
- [x] Verificação independente de cada alteração, correção de achados, suite Web/Release e revisão visual permitida pelo navegador.
- [ ] Publicar a Web usando Publish-Web.ps1 e fluxo existente; verificar recursos públicos. Alterações à API só se indispensáveis.
- [ ] Configuração operacional: inventário privado, salvaguarda existente verificada, master preservado, instituição/curso/turma/disciplinas, administrador escolar e seis contas com vínculos, revogação/eliminação lógica das anteriores. Verificar logins/isolamento e entregar credenciais privadamente. Sem apagar conteúdos históricos por inferência.

## Execution ledger
Ruling: avançar com o desenho apresentado — o utilizador pediu as modificações e reiterou a execução; não voltar a pedir aprovação do mesmo trabalho.
Ruling: usar uma conta institucional administrativa separada — necessária para configuração académica sem converter o master ou os alunos/docentes em administradores.

Verificação em 15/12: Web 179/179, ApiClient 117/117, API 385 passaram e 21 MySQL opt-in ignorados. Revisão independente sem P1/P2. API nova preserva ordenação anterior por omissão; a Web solicita ordem global por prazo. Sem migrações. Compilação identifica advisories pré-existentes NU1902/NU1903 em dependências Identity/Cryptography; atualização fora deste diff.

