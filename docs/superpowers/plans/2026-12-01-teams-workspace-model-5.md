# Integração do modelo 5 nos painéis SchoolGether

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Aplicar o modelo 5 da segunda série, aprovado pelo utilizador, aos quatro perfis reais, preservando as funcionalidades e autorizações existentes.

**Architecture:** Reutilizar os componentes Blazor e os clientes HTTP atuais. Separar apresentação da API; não copiar localStorage, dados ilustrativos ou ações simuladas do protótipo. Sem alterações à base de dados nesta integração visual.

**Tech Stack:** .NET 10, Blazor WASM, CSS, recursos resx, xUnit, Playwright para verificação visual local com fronteira HTTP controlada.

**Spec:** Pedido de 01/12/2026 e proposta aprovada em C:/PAP/outputs/schoolgether-modelos-teams-20261201/index.html?modelo=5. Menu mais escuro com divisórias, turmas em cartões com capas, detalhe contextual e área útil completa.

## Global Constraints

- Paleta #503465, #9475B5, #D9C7EB, #AACE91, #63903B; novo logótipo SchoolGether fornecido pelo utilizador.
- SaguiLearn é a empresa; conservar o seu símbolo no site institucional e substituir o logótipo do produto onde este é apresentado.
- Site público: apenas cores e logótipo; não mudar secções, textos, preços ou percursos.
- Manter permissões, isolamento por instituição, estados de carregamento/erro, paginação e preservação de pedidos incertos.
- Chat, tarefas e notificações gerais não têm API implementada nesta base. Identificar apenas nesses ecrãs a indisponibilidade, sem simular gravação/envio nem confundir suporte com chat escolar.
- Não apresentar contagens, turmas, membros ou publicações inventados.
- Sem novas dependências ou migrações. Registar o trabalho e enviar para ramo próprio do GitHub conforme instrução persistente do utilizador.

## Review Focus

- Aluno não obtém ferramentas de professor nem dados de outros contextos.
- Mudança de área/ano não apresenta uma turma anteriormente selecionada como se pertencesse ao novo resultado.
- Conteúdo incerto continua disponível ao reabrir planificações/materiais; não duplicar pedidos.
- As quatro áreas ocupam a largura disponível e são utilizáveis a 390px e com tema escuro.
- Estado funcional de chat/tarefas é explícito sem alegar implementação inexistente.

### Task 1: Navegação e turmas reais

Files: Identity/MemberWorkspace.razor; Learning/ClassroomOverview.razor; Layout/WorkspaceIcon.razor; Layout/WorkspaceMessages.resx; tests/SchoolGether.Web.Tests/TeamsWorkspaceTests.cs.

- [x] Escrever testes de seleção de turma/contexto e ausência de ferramentas docentes no aluno; verificar falha inicial.
- [x] Transformar os contextos reais em cartões agrupados por curso/turma/ano; seleção abre detalhe das disciplinas e encaminha para materiais/planificações reais.
- [x] Conservar seleção explícita e contexto/ano na navegação, sem filtrar silenciosamente uma página incompleta.
- [x] Adicionar entradas Atividade/Chat/Tarefas com aviso localizado de indisponibilidade, sem dados falsos.
- [x] Executar testes focados e build Web.

### Task 2: Estrutura dos administradores e sistema visual

Files: Platform/PlatformPanel.razor; Institutions/InstitutionPanel.razor; wwwroot/css/teams-workspace.css; wwwroot/index.html.

- [x] Aplicar cabeçalho roxo, menu escurecido com separadores e área ampla ao administrador global e institucional; conservar áreas filtradas por permissão, preferências e saída.
- [x] Criar folha final de estilos comum aos quatro painéis; adaptar a móvel, menus recolhíveis e temas sem estragar formulários, suporte ou diálogos.
- [x] Verificar visualmente os quatro perfis em claro/escuro e móvel.

### Task 3: Identidade pública e entrega

Files: Marketing/assets/; Marketing/brand-palette.css; Marketing/*.html; imagens de produto no Web.

- [x] Copiar logótipo integral fornecido e atualizar apenas imagens do produto e paleta pública; preservar marca SaguiLearn e estrutura.
- [x] Executar verificação focada de estrutura e inspecionar página inicial/empresa/contactos.
- [x] Rever diff, atualizar colaboracao-ia/ESTADO.md e registo datado, commit/push para ramo próprio e preparar PR.

## Registo de decisões

- Ruling: adaptar a interface aos módulos reais, sem construir um novo backend de mensagens/tarefas nesta entrega — o pedido atual é integrar o painel segundo as funcionalidades de cada perfil; a alternativa implicaria novos requisitos de autorização e persistência não existentes.
- Base confirmada: origin/feature/learning-materials b2c0369 (merge do PR #22), árvore limpa, ramo feature/teams-workspace-model-5.
