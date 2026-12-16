# Correções funcionais — 16 de dezembro de 2026

## Causas e soluções

- **Chat:** o TiDB publicado rejeitava `FOR SHARE` (erro 1235). O módulo escolhe bloqueios reais `FOR UPDATE` no TiDB e conserva os partilhados no MySQL. As permissões entre docentes da mesma instituição já estavam corretas, incluindo docentes sem turma atribuída; não foram alargadas. Os pedidos incertos conservam a chave idempotente e apresentam erros próprios de ligação, disponibilidade e limite de pedidos.
- **Turmas:** `2024/2027` não é um ano letivo válido. Mantém-se a exigência de anos consecutivos, com erro específico junto do campo e `errors.AcademicYear` na API. Criação válida e listagem têm regressão funcional.
- **Tarefas:** a criação dependia da lista de contextos reduzida pelos filtros. O formulário passa a carregar todos os contextos autorizados, com turma e disciplina separadas e obrigatórias. Os filtros predefinem valores e continuam independentes da criação. Mudar de turma limpa a disciplina anterior.
- **Estados vazios:** removidos apenas os blocos de mensagem e ações redundantes de Tarefas e Materiais. Os botões de criação dos cabeçalhos e as mensagens de outras páginas mantêm-se.
- **Fotografias:** anteriormente guardadas imediatamente, sem escolha de enquadramento, com limite de 2 MB. Agora há pré-visualização, recortar/ajustar, ampliação e posição horizontal/vertical, guardar/cancelar. Limite de 10 MiB para JPG/JPEG, PNG e WebP; normalização no servidor para WebP quadrado de 512 px, qualidade 90, correção de orientação EXIF e transparência. Mantêm-se a admissão global antes da leitura, os limites de memória, a troca atómica e o isolamento por conta.
- **Planificações:** o modelo tinha apenas texto. A criação aceita até cinco documentos, 10 MiB por ficheiro e 20 MiB no conjunto, reutilizando o armazenamento privado, validação de conteúdo, quota institucional de 100 MiB, limpeza e autorização existentes. Permite selecionar, ver nome/formato/tamanho, remover/substituir antes de guardar e descarregar posteriormente. Suporta PDF, DOCX, XLSX, PPTX, JPG/JPEG, PNG e WebP.

## Base de dados e alojamento

Migração EF `20261216010818_LessonPlanDocuments`: acrescenta somente `learning_lesson_plan.documents_json`, texto opcional. Sem alteração ou remoção de registos existentes. Metadados incluem nomes, formatos, tamanhos, hashes e chaves privadas; a API nunca expõe as chaves de armazenamento.

O modo explícito `LearningFiles:UseHostingPrivateFolder` resolve `../private/learning-files` fora da aplicação e da raiz pública; continuam as verificações de localização e reparse points. É a localização privada recomendada pelo [alojamento](https://help.monsterasp.net/websites/configuration/data-protection-keys). Desativado por omissão; ativação publicada e testes operacionais registados no relatório final. Não foram adicionadas dependências.

## Verificação local e revisão

- Web: 223 testes aprovados. ApiClient: 119 aprovados.
- API: execução inicial com 404 aprovados/21 ignorados e quatro falhas do ambiente Windows: o logger tentava escrever no Event Log protegido. A fábrica de testes de diagnóstico foi isolada desse recurso do sistema; os 18 testes de diagnóstico passaram na repetição. Repetição integral: **408 aprovados, 21 testes MySQL optativos ignorados**. O teste de conversas MySQL foi executado separadamente: **1 aprovado**.
- Cobertura focada: fotografias 17 API + 9 Web; planificações/ficheiros 19 API + 24 Web; chat/turmas 15 API e 24 Web, além de MySQL descartável. Estes números sobrepõem-se às suites integrais.
- Duas revisões independentes cobriram fotografias/tarefas e chat/turmas/planificações/localização privada, sem problemas materiais identificados.
- A migração SQL foi inspecionada: apenas `ADD documents_json text NULL` e registo EF.

## Limites explícitos

- Formatos binários antigos DOC/XLS/PPT e ficheiros com macros não são aceites; usar os formatos Office modernos indicados no seletor.
- Os documentos são descarregados para consulta no visualizador do utilizador; não há editor/visualizador Office incorporado. A substituição após criar a planificação não faz parte deste percurso de nova planificação.
- Fotografias têm limites de dimensões/descodificação além dos 10 MiB para proteger o servidor de 256 MB; imagens animadas e ficheiros corrompidos são recusados.
- Os bloqueios TiDB serializam escritas de conversas dentro da instituição; não se ativaram funções de bloqueio sem efeito.
- O suporte permanece desativado na configuração de produção, conforme os requisitos operacionais anteriores; não se afirma que esse módulo esteja integralmente disponível.
- Os avisos NuGet NU1902/NU1903 de pacotes de identidade/criptografia já existiam e permanecem fora destas alterações.
- Testes MySQL optativos não executados devem ser distinguidos dos testes SQLite e das verificações no TiDB publicado.

## Publicação e testes reais

Publicadas API e Web, sem integração forçada em main/develop. API: fonte `243ef65198606c3781ec8be31bc07d393db387c9`; Web final `12c6a9ae0badbe0eb83261cf486bee8e78ff2b5b`; Pages `7fb492e`. CI final aprovado (execução 49736292004); saúde/prontidão HTTP 200 e manifesto público verificado.

Ensaios reais concluídos:

- Cátia e João abriram a conversa, trocaram mensagens nos dois sentidos, repetiram a mesma chave sem duplicar e voltaram a entrar para confirmar persistência.
- Turma com ano inválido: HTTP 400 e `errors.AcademicYear`; turma válida criada, listada e arquivada exclusivamente pelo ensaio.
- Fotografias: ficheiro com exatamente 10 MiB aceite, maior recusado com 413; ficheiro inválido/opções inválidas com 400; diferentes enquadramentos produziram resultados distintos; saída comprimida de 4 602 bytes persistiu após nova autenticação. Guardar/cancelar e controlos de ampliação/posição verificados no navegador. A fotografia anterior do administrador foi reposta **byte a byte**, confirmada por GET autenticado (276 293 bytes).
- Planificações com três e cinco documentos (PDF/PNG/DOCX/XLSX/PPTX): criação atómica, repetição sem duplicar IDs, aluno sem acesso ao rascunho, outro docente sem acesso, acesso após publicação e downloads com hashes idênticos; metadados persistiram após nova sessão. Ambas as planificações de ensaio foram arquivadas e as sessões de teste terminadas.
- Nova tarefa criada **pelo site sem filtros prévios**, turma e disciplina escolhidas no formulário; «Rascunho guardado» e registo na listagem confirmados. Apenas a tarefa temporária foi arquivada; estado confirmado na base de dados.
- Navegador: seleção de vários documentos, nome/formato/tamanho, remoção, substituição e cancelamento antes de guardar. Materiais e tarefas sem os blocos vazios solicitados.
- O teste móvel encontrou overflow no editor de fotografia; correção publicada e repetida a 390 px: largura útil/scroll **375/375**, sem deslocamento horizontal. Controlos empilhados sob a pré-visualização. Verificação final também a 640 px: largura útil/scroll **625/625**, seletor e controlos contidos no cartão. A largura de 768 px foi igualmente verificada.

A migração preservou as contagens existentes de instituições (3), contas (15), turmas (1) e planificações (0) antes dos ensaios. Foram guardadas cópias cifradas verificadas da API e da base de dados antes da alteração. A exportação TiDB usou `--skip-lock-tables`, pois o mysqldump com `--single-transaction` falha no savepoint; não se apresenta essa exportação como snapshot transacional consistente.

Limites da validação: não foram usadas credenciais de uma segunda instituição na produção (não estavam disponíveis); o isolamento entre instituições passou nos testes HTTP controlados. Maria não foi usada para autenticação por não termos a sua palavra-passe; o seu estado de docente sem atribuições foi confirmado por leitura e o mesmo cenário foi testado com HTTP/MySQL controlados. PDF, PNG, DOCX, XLSX e PPTX tiveram upload e download reais com hashes idênticos no alojamento; não foi ensaiada a abertura em aplicações Office/visores nativos. JPEG e WebP não tiveram ensaio específico como documentos de planificação. Não foi ensaiada utilização em dispositivos físicos nem uma prova de carga. Os limites de autenticação foram respeitados, com espera quando houve HTTP 429.

Evidência privada local (sem credenciais nos relatórios): `C:/PAP/artifacts/functional-fixes-20261216/`, incluindo resultados hosted-*, migração, restauro e capturas do navegador.


## Ficheiros modificados

- `docs/functional-corrections-20261216.md`
- `docs/superpowers/plans/2026-12-16-functional-corrections.md`
- `src/Backend/SchoolGether.Api/Academic/AcademicExceptionHandler.cs`
- `src/Backend/SchoolGether.Api/Identity/ProfilePhotoController.cs`
- `src/Backend/SchoolGether.Api/Learning/LearningFileLocation.cs`
- `src/Backend/SchoolGether.Api/Learning/LessonPlansController.cs`
- `src/Backend/SchoolGether.Api/Program.cs`
- `src/Backend/SchoolGether.Api/Resources/ApiMessages.resx`
- `src/Backend/SchoolGether.Api/Resources/Identity/ProfilePhotoMessages.resx`
- `src/Backend/SchoolGether.Application/Academic/AcademicClassService.cs`
- `src/Backend/SchoolGether.Application/Identity/ProfilePhotoService.cs`
- `src/Backend/SchoolGether.Application/Learning/LessonPlanDocuments.cs`
- `src/Backend/SchoolGether.Application/Learning/LessonPlanService.cs`
- `src/Backend/SchoolGether.Domain/Learning/LessonPlan.cs`
- `src/Backend/SchoolGether.Infrastructure/Academic/ConversationDirectory.cs`
- `src/Backend/SchoolGether.Infrastructure/Identity/ProfilePhotoValidator.cs`
- `src/Backend/SchoolGether.Infrastructure/Learning/LearningFileCleanup.cs`
- `src/Backend/SchoolGether.Infrastructure/Learning/LearningFileUsageDirectory.cs`
- `src/Backend/SchoolGether.Infrastructure/Learning/LessonPlanPersistence.cs`
- `src/Backend/SchoolGether.Infrastructure/Persistence/Migrations/20261216010818_LessonPlanDocuments.Designer.cs`
- `src/Backend/SchoolGether.Infrastructure/Persistence/Migrations/20261216010818_LessonPlanDocuments.cs`
- `src/Backend/SchoolGether.Infrastructure/Persistence/Migrations/SchoolGetherDbContextModelSnapshot.cs`
- `src/Clients/SchoolGether.Web/Academic/AcademicClassEditor.razor`
- `src/Clients/SchoolGether.Web/Conversations/ChatMessages.resx`
- `src/Clients/SchoolGether.Web/Conversations/ChatWorkspace.razor`
- `src/Clients/SchoolGether.Web/Coursework/CourseworkMessages.resx`
- `src/Clients/SchoolGether.Web/Coursework/CourseworkWorkspace.Editor.cs`
- `src/Clients/SchoolGether.Web/Coursework/CourseworkWorkspace.Search.cs`
- `src/Clients/SchoolGether.Web/Coursework/CourseworkWorkspace.razor`
- `src/Clients/SchoolGether.Web/Identity/ProfilePhotoEditor.razor`
- `src/Clients/SchoolGether.Web/Identity/ProfilePhotoMessages.resx`
- `src/Clients/SchoolGether.Web/Identity/ProfilePhotoState.cs`
- `src/Clients/SchoolGether.Web/Learning/LessonPlanMessages.resx`
- `src/Clients/SchoolGether.Web/Learning/LessonPlans.razor`
- `src/Clients/SchoolGether.Web/Learning/LessonPlans.razor.css`
- `src/Clients/SchoolGether.Web/Learning/PendingLearningCreation.cs`
- `src/Clients/SchoolGether.Web/Learning/TeachingMaterials.razor`
- `src/Clients/SchoolGether.Web/Resources/UiMessages.resx`
- `src/Clients/SchoolGether.Web/wwwroot/css/workspace-chrome.css`
- `src/Clients/SchoolGether.Web/wwwroot/index.html`
- `src/Shared/SchoolGether.ApiClient/Identity/ProfilePhotoApiClient.cs`
- `src/Shared/SchoolGether.ApiClient/Learning/LessonPlansApiClient.cs`
- `src/Shared/SchoolGether.Contracts/Identity/ProfilePhotoResize.cs`
- `src/Shared/SchoolGether.Contracts/Learning/LessonPlanContracts.cs`
- `tests/SchoolGether.Api.IntegrationTests/AcademicClassTests.cs`
- `tests/SchoolGether.Api.IntegrationTests/ApiFactory.cs`
- `tests/SchoolGether.Api.IntegrationTests/ConversationHttpTests.cs`
- `tests/SchoolGether.Api.IntegrationTests/ConversationLockSqlTests.cs`
- `tests/SchoolGether.Api.IntegrationTests/LearningFileLocationTests.cs`
- `tests/SchoolGether.Api.IntegrationTests/LessonPlanDocumentsHttpTests.cs`
- `tests/SchoolGether.Api.IntegrationTests/ProfilePhotoHttpTests.cs`
- `tests/SchoolGether.Api.IntegrationTests/ProfilePhotoTransformTests.cs`
- `tests/SchoolGether.Web.Tests/AcademicClassEditorValidationTests.cs`
- `tests/SchoolGether.Web.Tests/ChatWorkspaceTests.cs`
- `tests/SchoolGether.Web.Tests/CourseworkWorkspaceTests.cs`
- `tests/SchoolGether.Web.Tests/LearningWorkspaceTests.cs`
- `tests/SchoolGether.Web.Tests/LessonPlanDocumentWorkspaceTests.cs`
- `tests/SchoolGether.Web.Tests/ProfilePhotoEditorTests.cs`
